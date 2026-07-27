using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace JumpKingHttpCommandBroker
{
    public sealed class CommandQueueRegistry
    {
        public static readonly CommandQueueRegistry Instance = new CommandQueueRegistry();

        private readonly ConcurrentDictionary<string, ConcurrentQueue<QueuedCommand>> _queues =
            new ConcurrentDictionary<string, ConcurrentQueue<QueuedCommand>>(StringComparer.OrdinalIgnoreCase);

        private CommandQueueRegistry()
        {
        }

        public bool Register(string target)
        {
            if (string.IsNullOrWhiteSpace(target))
            {
                return false;
            }

            return _queues.TryAdd(target, new ConcurrentQueue<QueuedCommand>());
        }

        public bool Enqueue(string target, string command)
        {
            return Enqueue(target, null, command);
        }

        public bool Enqueue(string target, string user, string command)
        {
            ConcurrentQueue<QueuedCommand> queue;

            if (string.IsNullOrWhiteSpace(target) ||
                string.IsNullOrWhiteSpace(command) ||
                !_queues.TryGetValue(target, out queue))
            {
                return false;
            }

            queue.Enqueue(new QueuedCommand(NormalizeUser(user), command));
            return true;
        }

        public bool TryDequeue(string target, out string command)
        {
            string user;
            return TryDequeue(target, out user, out command);
        }

        public bool TryDequeue(string target, out string user, out string command)
        {
            user = null;
            command = null;

            ConcurrentQueue<QueuedCommand> queue;
            QueuedCommand queuedCommand;

            if (string.IsNullOrWhiteSpace(target) ||
                !_queues.TryGetValue(target, out queue) ||
                !queue.TryDequeue(out queuedCommand))
            {
                return false;
            }

            user = queuedCommand.User;
            command = queuedCommand.Command;
            return true;
        }

        public int GetCount(string target)
        {
            ConcurrentQueue<QueuedCommand> queue;
            return !string.IsNullOrWhiteSpace(target) && _queues.TryGetValue(target, out queue)
                ? queue.Count
                : -1;
        }

        public bool IsRegistered(string target)
        {
            return !string.IsNullOrWhiteSpace(target) && _queues.ContainsKey(target);
        }

        public string[] GetTargets()
        {
            var targets = new List<string>(_queues.Keys);
            targets.Sort(StringComparer.OrdinalIgnoreCase);
            return targets.ToArray();
        }

        private static string NormalizeUser(string user)
        {
            return string.IsNullOrWhiteSpace(user) ? null : user.Trim();
        }

        private sealed class QueuedCommand
        {
            public QueuedCommand(string user, string command)
            {
                User = user;
                Command = command;
            }

            public string User { get; private set; }
            public string Command { get; private set; }
        }
    }
}
