using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace JumpKingHttpCommandBroker
{
    public sealed class StateSnapshotRegistry
    {
        public static readonly StateSnapshotRegistry Instance = new StateSnapshotRegistry();

        private readonly ConcurrentDictionary<string, string> _snapshots =
            new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private StateSnapshotRegistry()
        {
        }

        public bool Publish(string target, string json)
        {
            if (!CommandQueueRegistry.Instance.IsRegistered(target) ||
                string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            _snapshots[target] = json.Trim();
            return true;
        }

        public bool TryGet(string target, out string json)
        {
            json = null;
            return !string.IsNullOrWhiteSpace(target) &&
                _snapshots.TryGetValue(target, out json);
        }

        public bool Clear(string target)
        {
            string removed;
            return !string.IsNullOrWhiteSpace(target) &&
                _snapshots.TryRemove(target, out removed);
        }

        public KeyValuePair<string, string>[] GetAll()
        {
            var snapshots = new List<KeyValuePair<string, string>>(_snapshots);
            snapshots.Sort(
                delegate(KeyValuePair<string, string> left, KeyValuePair<string, string> right)
                {
                    return StringComparer.OrdinalIgnoreCase.Compare(left.Key, right.Key);
                }
            );
            return snapshots.ToArray();
        }
    }
}
