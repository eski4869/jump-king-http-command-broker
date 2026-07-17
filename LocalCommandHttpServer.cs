using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace JumpKingHttpCommandBroker
{
    public sealed class LocalCommandHttpServer
    {
        private readonly CommandQueueRegistry _registry;
        private readonly int _port;
        private readonly object _sync = new object();
        private HttpListener _listener;
        private Thread _thread;
        private bool _running;

        public LocalCommandHttpServer(CommandQueueRegistry registry, int port)
        {
            _registry = registry;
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
            if (IsTargetsPath(context.Request.Url))
            {
                WriteText(context.Response, 200, string.Join("\n", _registry.GetTargets()));
                return;
            }

            if (!IsCommandPath(context.Request.Url))
            {
                WriteText(context.Response, 404, "not found");
                return;
            }

            string target;
            string command;

            if (!TryReadCommand(context.Request, out target, out command))
            {
                WriteText(context.Response, 400, "bad request");
                return;
            }

            if (!_registry.Enqueue(target, command))
            {
                WriteText(context.Response, 400, "unknown target");
                return;
            }

            WriteText(context.Response, 202, "queued");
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

        private static bool TryReadCommand(HttpListenerRequest request, out string target, out string command)
        {
            target = null;
            command = null;

            if (request.HttpMethod == "GET")
            {
                target = request.QueryString["target"];
                command = request.QueryString["command"];
                return !string.IsNullOrWhiteSpace(target) && !string.IsNullOrWhiteSpace(command);
            }

            if (request.HttpMethod != "POST")
            {
                return false;
            }

            string body;
            using (var reader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8))
            {
                body = reader.ReadToEnd();
            }

            target = ExtractJsonString(body, "target");
            command = ExtractJsonString(body, "command");
            return !string.IsNullOrWhiteSpace(target) && !string.IsNullOrWhiteSpace(command);
        }

        private static string ExtractJsonString(string json, string key)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key))
            {
                return null;
            }

            string token = "\"" + key + "\"";
            int keyIndex = json.IndexOf(token, StringComparison.OrdinalIgnoreCase);

            if (keyIndex < 0)
            {
                return null;
            }

            int colonIndex = json.IndexOf(':', keyIndex + token.Length);

            if (colonIndex < 0)
            {
                return null;
            }

            int startQuote = json.IndexOf('"', colonIndex + 1);

            if (startQuote < 0)
            {
                return null;
            }

            var result = new StringBuilder();
            bool escaping = false;

            for (int i = startQuote + 1; i < json.Length; i++)
            {
                char c = json[i];

                if (escaping)
                {
                    result.Append(c);
                    escaping = false;
                    continue;
                }

                if (c == '\\')
                {
                    escaping = true;
                    continue;
                }

                if (c == '"')
                {
                    return result.ToString();
                }

                result.Append(c);
            }

            return null;
        }

        private static void WriteText(HttpListenerResponse response, int statusCode, string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text ?? string.Empty);
            response.StatusCode = statusCode;
            response.ContentType = "text/plain; charset=utf-8";
            response.ContentLength64 = bytes.Length;
            response.OutputStream.Write(bytes, 0, bytes.Length);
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
