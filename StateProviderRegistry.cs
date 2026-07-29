using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace JumpKingHttpCommandBroker
{
    public sealed class StateProviderRegistry
    {
        public static readonly StateProviderRegistry Instance =
            new StateProviderRegistry();

        private readonly ConcurrentDictionary<string, Func<string>> _providers =
            new ConcurrentDictionary<string, Func<string>>(
                StringComparer.OrdinalIgnoreCase
            );

        private StateProviderRegistry()
        {
        }

        public bool Register(string target, Func<string> provider)
        {
            if (string.IsNullOrWhiteSpace(target) || provider == null)
            {
                return false;
            }

            _providers[target] = provider;
            return true;
        }

        public bool IsRegistered(string target)
        {
            return !string.IsNullOrWhiteSpace(target) &&
                _providers.ContainsKey(target);
        }

        public bool TryGet(string target, out string json)
        {
            json = null;

            Func<string> provider;
            if (string.IsNullOrWhiteSpace(target) ||
                !_providers.TryGetValue(target, out provider))
            {
                return false;
            }

            try
            {
                json = provider();
            }
            catch
            {
                json = null;
                return false;
            }

            return !string.IsNullOrWhiteSpace(json);
        }

        public KeyValuePair<string, string>[] GetAll()
        {
            var states = new List<KeyValuePair<string, string>>();

            foreach (KeyValuePair<string, Func<string>> entry in _providers)
            {
                string json;
                try
                {
                    json = entry.Value();
                }
                catch
                {
                    continue;
                }
                if (!string.IsNullOrWhiteSpace(json))
                {
                    states.Add(new KeyValuePair<string, string>(entry.Key, json));
                }
            }

            states.Sort(
                delegate(KeyValuePair<string, string> left,
                    KeyValuePair<string, string> right)
                {
                    return StringComparer.OrdinalIgnoreCase.Compare(
                        left.Key,
                        right.Key
                    );
                }
            );
            return states.ToArray();
        }
    }
}
