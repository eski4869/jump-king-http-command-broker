using System;
using JumpKingHttpCommandBroker;

namespace JumpKingHttpCommandBroker.Tests
{
    [TestClass]
    public sealed class StateProviderRegistryTests
    {
        [TestMethod]
        public void Register_RejectsInvalidArguments()
        {
            Assert.IsFalse(StateProviderRegistry.Instance.Register(null, GetState));
            Assert.IsFalse(StateProviderRegistry.Instance.Register("target", null));
        }

        [TestMethod]
        public void TryGet_InvokesProviderForEachRequest()
        {
            string target = NewTarget();
            int calls = 0;
            Assert.IsTrue(StateProviderRegistry.Instance.Register(
                target,
                delegate
                {
                    calls++;
                    return "{\"calls\":" + calls + "}";
                }
            ));

            string first;
            string second;
            Assert.IsTrue(StateProviderRegistry.Instance.TryGet(target, out first));
            Assert.IsTrue(StateProviderRegistry.Instance.TryGet(target, out second));
            Assert.AreEqual("{\"calls\":1}", first);
            Assert.AreEqual("{\"calls\":2}", second);
        }

        [TestMethod]
        public void Register_ReplacesProviderForSameTarget()
        {
            string target = NewTarget();
            Assert.IsTrue(StateProviderRegistry.Instance.Register(
                target,
                delegate { return "{\"value\":1}"; }
            ));
            Assert.IsTrue(StateProviderRegistry.Instance.Register(
                target,
                delegate { return "{\"value\":2}"; }
            ));

            string json;
            Assert.IsTrue(StateProviderRegistry.Instance.TryGet(target, out json));
            Assert.AreEqual("{\"value\":2}", json);
        }

        [TestMethod]
        public void TryGet_RejectsUnknownOrEmptyState()
        {
            string target = NewTarget();
            Assert.IsTrue(StateProviderRegistry.Instance.Register(
                target,
                delegate { return null; }
            ));

            string json;
            Assert.IsFalse(StateProviderRegistry.Instance.TryGet(NewTarget(), out json));
            Assert.IsFalse(StateProviderRegistry.Instance.TryGet(target, out json));
        }

        [TestMethod]
        public void TryGet_ContainsProviderException()
        {
            string target = NewTarget();
            Assert.IsTrue(StateProviderRegistry.Instance.Register(
                target,
                delegate { throw new InvalidOperationException("failed"); }
            ));

            string json;
            Assert.IsFalse(StateProviderRegistry.Instance.TryGet(target, out json));
            Assert.IsNull(json);
        }

        private static string GetState()
        {
            return "{}";
        }

        private static string NewTarget()
        {
            return "state-test-" + Guid.NewGuid().ToString("N");
        }
    }
}
