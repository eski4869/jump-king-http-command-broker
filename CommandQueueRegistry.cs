using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace JumpKingHttpCommandBroker
{
    public sealed class CommandQueueRegistry
    {
        public static readonly CommandQueueRegistry Instance = new CommandQueueRegistry();

        private readonly ConcurrentDictionary<string, ConcurrentQueue<string>> _queues =
            new ConcurrentDictionary<string, ConcurrentQueue<string>>(StringComparer.OrdinalIgnoreCase);

        private CommandQueueRegistry()
        {
        }

        public bool Register(string target)
        {
            if (string.IsNullOrWhiteSpace(target))
            {
                return false;
            }

            return _queues.TryAdd(target, new ConcurrentQueue<string>());
        }

        public bool Enqueue(string target, string command)
        {
            ConcurrentQueue<string> queue;

            if (string.IsNullOrWhiteSpace(target) ||
                string.IsNullOrWhiteSpace(command) ||
                !_queues.TryGetValue(target, out queue))
            {
                return false;
            }

            queue.Enqueue(command);
            return true;
        }

        public bool TryDequeue(string target, out string command)
        {
            command = null;

            ConcurrentQueue<string> queue;
            return !string.IsNullOrWhiteSpace(target) &&
                _queues.TryGetValue(target, out queue) &&
                queue.TryDequeue(out command);
        }

        public int GetCount(string target)
        {
            ConcurrentQueue<string> queue;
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
    }
}
