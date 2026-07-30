using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Threading;

namespace JumpKingHttpCommandBroker
{
    public sealed class LocalCommandHttpServer
    {
        private readonly CommandQueueRegistry _registry;
        private readonly StateProviderRegistry _states;
        private readonly int _port;
        private readonly object _sync = new object();
        private HttpListener _listener;
        private Thread _thread;
        private bool _running;

        public LocalCommandHttpServer(CommandQueueRegistry registry, int port)
            : this(registry, StateProviderRegistry.Instance, port)
        {
        }

        public LocalCommandHttpServer(
            CommandQueueRegistry registry,
            StateProviderRegistry states,
            int port
        )
        {
            _registry = registry;
            _states = states;
            _port = port;
        }

        public bool IsRunning
        {
            get { return _running; }
        }

        public void Start()
        {
            lock (_sync)
            {
                if (_running)
                {
                    return;
                }

                try
                {
                    _listener = new HttpListener();
                    _listener.Prefixes.Add("http://127.0.0.1:" + _port + "/");
                    _listener.Start();
                    _running = true;

                    _thread = new Thread(ListenLoop);
                    _thread.IsBackground = true;
                    _thread.Name = "JumpKingHttpCommandBroker";
                    _thread.Start();

                    Log("HTTP server started on 127.0.0.1:" + _port);
                }
                catch (Exception ex)
                {
                    _running = false;
                    SafeCloseListener();
                    Log("HTTP server start failed: " + ex.Message);
                }
            }
        }

        public void Stop()
        {
            lock (_sync)
            {
                if (!_running)
                {
                    return;
                }

                _running = false;
                SafeCloseListener();
                Log("HTTP server stopped");
            }
        }

        private void ListenLoop()
        {
            while (_running)
            {
                try
                {
                    HttpListenerContext context = _listener.GetContext();
                    HandleRequest(context);
                }
                catch (HttpListenerException)
                {
                    if (_running)
                    {
                        Log("HTTP listener stopped unexpectedly");
                    }
                }
                catch (ObjectDisposedException)
                {
                }
                catch (Exception ex)
                {
                    Log("HTTP request failed: " + ex.Message);
                }
            }
        }

        private void HandleRequest(HttpListenerContext context)
        {
            if (!string.Equals(context.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                WriteText(context.Response, 405, "method not allowed");
                return;
            }

            if (IsTargetsPath(context.Request.Url))
            {
                WriteText(context.Response, 200, string.Join("\n", _registry.GetTargets()));
                return;
            }

            if (IsStatesPath(context.Request.Url))
            {
                HandleStatesRequest(context);
                return;
            }

            if (!IsCommandPath(context.Request.Url))
            {
                WriteText(context.Response, 404, "not found");
                return;
            }

            string target;
            IReadOnlyDictionary<string, string> parameters;

            if (!TryReadCommand(context.Request, out target, out parameters))
            {
                WriteText(context.Response, 400, "bad request");
                return;
            }

            if (!_registry.Enqueue(target, parameters))
            {
                WriteText(context.Response, 400, "unknown target");
                return;
            }

            WriteText(context.Response, 202, "queued");
        }

        private void HandleStatesRequest(HttpListenerContext context)
        {
            string target = context.Request.QueryString["target"];

            if (target == null)
            {
                WriteJson(context.Response, 200, BuildStatesJson(_states.GetAll()));
                return;
            }

            if (string.IsNullOrWhiteSpace(target))
            {
                WriteText(context.Response, 400, "bad request");
                return;
            }

            if (!_states.IsRegistered(target))
            {
                WriteText(context.Response, 404, "unknown target");
                return;
            }

            string json;
            if (!_states.TryGet(target, out json))
            {
                WriteNoContent(context.Response);
                return;
            }

            WriteJson(context.Response, 200, json);
        }

        private static bool IsCommandPath(Uri url)
        {
            return url != null &&
                string.Equals(url.AbsolutePath, "/command", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsTargetsPath(Uri url)
        {
            return url != null &&
                string.Equals(url.AbsolutePath, "/targets", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsStatesPath(Uri url)
        {
            return url != null &&
                string.Equals(url.AbsolutePath, "/states", StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryReadCommand(
            HttpListenerRequest request,
            out string target,
            out IReadOnlyDictionary<string, string> parameters
        )
        {
            target = request.QueryString["target"];
            var values = new Dictionary<string, string>(
                StringComparer.OrdinalIgnoreCase
            );

            string[] keys = request.QueryString.AllKeys;
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                if (string.IsNullOrWhiteSpace(key) ||
                    string.Equals(key, "target", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                values[key] = request.QueryString[key] ?? string.Empty;
            }

            parameters = values;
            return !string.IsNullOrWhiteSpace(target) && values.Count > 0;
        }

        private static string BuildStatesJson(
            KeyValuePair<string, string>[] snapshots
        )
        {
            var result = new StringBuilder();
            result.Append('{');

            for (int i = 0; i < snapshots.Length; i++)
            {
                if (i > 0)
                {
                    result.Append(',');
                }

                result.Append('"');
                AppendEscapedJsonString(result, snapshots[i].Key);
                result.Append("\":");
                result.Append(snapshots[i].Value);
            }

            result.Append('}');
            return result.ToString();
        }

        private static void AppendEscapedJsonString(StringBuilder result, string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];

                switch (c)
                {
                    case '"':
                        result.Append("\\\"");
                        break;
                    case '\\':
                        result.Append("\\\\");
                        break;
                    case '\b':
                        result.Append("\\b");
                        break;
                    case '\f':
                        result.Append("\\f");
                        break;
                    case '\n':
                        result.Append("\\n");
                        break;
                    case '\r':
                        result.Append("\\r");
                        break;
                    case '\t':
                        result.Append("\\t");
                        break;
                    default:
                        if (c < 32)
                        {
                            result.Append("\\u");
                            result.Append(((int)c).ToString("x4"));
                        }
                        else
                        {
                            result.Append(c);
                        }
                        break;
                }
            }
        }

        private static void WriteText(HttpListenerResponse response, int statusCode, string text)
        {
            WriteResponse(response, statusCode, "text/plain; charset=utf-8", text);
        }

        private static void WriteJson(HttpListenerResponse response, int statusCode, string json)
        {
            WriteResponse(response, statusCode, "application/json; charset=utf-8", json);
        }

        private static void WriteResponse(
            HttpListenerResponse response,
            int statusCode,
            string contentType,
            string text
        )
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text ?? string.Empty);
            response.StatusCode = statusCode;
            response.ContentType = contentType;
            response.Headers["Cache-Control"] = "no-store";
            response.ContentLength64 = bytes.Length;
            response.OutputStream.Write(bytes, 0, bytes.Length);
            response.OutputStream.Close();
        }

        private static void WriteNoContent(HttpListenerResponse response)
        {
            response.StatusCode = 204;
            response.Headers["Cache-Control"] = "no-store";
            response.ContentLength64 = 0;
            response.OutputStream.Close();
        }

        private void SafeCloseListener()
        {
            try
            {
                if (_listener != null)
                {
                    _listener.Close();
                    _listener = null;
                }
            }
            catch
            {
            }
        }

        private static void Log(string message)
        {
            try
            {
                JumpKing.Program.crashLog.AddErrorMessage("[JumpKingHttpCommandBroker] " + message);
            }
            catch
            {
            }
        }
    }
}
