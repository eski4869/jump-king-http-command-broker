using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace JumpKingHttpCommandBroker
{
    public sealed class CommandQueueRegistry
    {
        public static readonly CommandQueueRegistry Instance = new CommandQueueRegistry();

        private readonly ConcurrentDictionary<
            string,
            ConcurrentQueue<IReadOnlyDictionary<string, string>>
        > _queues = new ConcurrentDictionary<
            string,
            ConcurrentQueue<IReadOnlyDictionary<string, string>>
        >(StringComparer.OrdinalIgnoreCase);

        private CommandQueueRegistry()
        {
        }

        public bool Register(string target)
        {
            if (string.IsNullOrWhiteSpace(target))
            {
                return false;
            }

            return _queues.TryAdd(
                target,
                new ConcurrentQueue<IReadOnlyDictionary<string, string>>()
            );
        }

        public bool Enqueue(
            string target,
            IReadOnlyDictionary<string, string> parameters
        )
        {
            ConcurrentQueue<IReadOnlyDictionary<string, string>> queue;

            if (string.IsNullOrWhiteSpace(target) ||
                parameters == null ||
                parameters.Count == 0 ||
                !_queues.TryGetValue(target, out queue))
            {
                return false;
            }

            IReadOnlyDictionary<string, string> copy = CopyParameters(parameters);
            if (copy.Count == 0)
            {
                return false;
            }

            queue.Enqueue(copy);
            return true;
        }

        public bool TryDequeue(
            string target,
            out IReadOnlyDictionary<string, string> parameters
        )
        {
            parameters = null;

            ConcurrentQueue<IReadOnlyDictionary<string, string>> queue;

            if (string.IsNullOrWhiteSpace(target) ||
                !_queues.TryGetValue(target, out queue) ||
                !queue.TryDequeue(out parameters))
            {
                return false;
            }

            return true;
        }

        public int GetCount(string target)
        {
            ConcurrentQueue<IReadOnlyDictionary<string, string>> queue;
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

        private static IReadOnlyDictionary<string, string> CopyParameters(
            IReadOnlyDictionary<string, string> parameters
        )
        {
            var copy = new Dictionary<string, string>(
                StringComparer.OrdinalIgnoreCase
            );

            foreach (KeyValuePair<string, string> parameter in parameters)
            {
                if (string.IsNullOrWhiteSpace(parameter.Key))
                {
                    continue;
                }

                copy[parameter.Key] = parameter.Value ?? string.Empty;
            }

            return new ReadOnlyDictionary<string, string>(copy);
        }
    }
}
