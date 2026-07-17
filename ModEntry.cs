using System;
using JumpKing.Mods;

namespace JumpKingHttpCommandBroker
{
    [JumpKingMod("eski4869.JumpKingHttpCommandBroker")]
    public static class ModEntry
    {
        private const int Port = 8081;
        private static LocalCommandHttpServer _server;
        private static bool _processExitRegistered;

        [BeforeLevelLoad]
        public static void BeforeLevelLoad()
        {
            StartServer();
        }

        [OnLevelStart]
        public static void OnLevelStart()
        {
            StartServer();
        }

        private static void StartServer()
        {
            if (_server == null)
            {
                _server = new LocalCommandHttpServer(CommandQueueRegistry.Instance, Port);
            }

            _server.Start();
            RegisterProcessExit();
        }

        private static void RegisterProcessExit()
        {
            if (_processExitRegistered)
            {
                return;
            }

            AppDomain.CurrentDomain.ProcessExit += OnProcessExit;
            _processExitRegistered = true;
        }

        private static void OnProcessExit(object sender, EventArgs e)
        {
            StopServer();
        }

        private static void StopServer()
        {
            if (_server != null)
            {
                _server.Stop();
            }
        }
    }
}
