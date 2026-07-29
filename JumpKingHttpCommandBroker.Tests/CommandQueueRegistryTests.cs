using System;
using System.Collections.Generic;
using JumpKingHttpCommandBroker;

[assembly: DoNotParallelize]

namespace JumpKingHttpCommandBroker.Tests
{
    [TestClass]
    public sealed class CommandQueueRegistryTests
    {
        [TestMethod]
        public void Enqueue_RejectsUnknownTarget()
        {
            var parameters = new Dictionary<string, string>
            {
                { "command", "activate" }
            };

            Assert.IsFalse(CommandQueueRegistry.Instance.Enqueue(
                NewTarget(),
                parameters
            ));
        }

        [TestMethod]
        public void Enqueue_RejectsParametersWithoutAUsableKey()
        {
            string target = RegisterTarget();
            var parameters = new Dictionary<string, string>
            {
                { " ", "activate" }
            };

            Assert.IsFalse(CommandQueueRegistry.Instance.Enqueue(
                target,
                parameters
            ));
        }

        [TestMethod]
        public void Enqueue_CopiesArbitraryParameters()
        {
            string target = RegisterTarget();
            var source = new Dictionary<string, string>
            {
                { "command", "save" },
                { "key", "slot-a" },
                { "user", "alice" }
            };

            Assert.IsTrue(CommandQueueRegistry.Instance.Enqueue(target, source));
            source["key"] = "changed";

            IReadOnlyDictionary<string, string> queued;
            Assert.IsTrue(CommandQueueRegistry.Instance.TryDequeue(
                target,
                out queued
            ));
            Assert.AreEqual("save", queued["command"]);
            Assert.AreEqual("slot-a", queued["key"]);
            Assert.AreEqual("alice", queued["user"]);
        }

        [TestMethod]
        public void DequeuedParameters_AreCaseInsensitiveAndReadOnly()
        {
            string target = RegisterTarget();
            var source = new Dictionary<string, string>
            {
                { "Command", "activate" }
            };

            Assert.IsTrue(CommandQueueRegistry.Instance.Enqueue(target, source));

            IReadOnlyDictionary<string, string> queued;
            Assert.IsTrue(CommandQueueRegistry.Instance.TryDequeue(
                target,
                out queued
            ));
            Assert.AreEqual("activate", queued["command"]);

            IDictionary<string, string> mutable =
                (IDictionary<string, string>)queued;
            Assert.ThrowsExactly<NotSupportedException>(
                delegate { mutable["command"] = "changed"; }
            );
        }

        [TestMethod]
        public void Queues_AreIndependentPerTarget()
        {
            string first = RegisterTarget();
            string second = RegisterTarget();

            Assert.IsTrue(CommandQueueRegistry.Instance.Enqueue(
                first,
                Parameters("first")
            ));
            Assert.IsTrue(CommandQueueRegistry.Instance.Enqueue(
                second,
                Parameters("second")
            ));

            IReadOnlyDictionary<string, string> queued;
            Assert.IsTrue(CommandQueueRegistry.Instance.TryDequeue(
                second,
                out queued
            ));
            Assert.AreEqual("second", queued["command"]);
            Assert.AreEqual(1, CommandQueueRegistry.Instance.GetCount(first));
        }

        private static Dictionary<string, string> Parameters(string command)
        {
            return new Dictionary<string, string>
            {
                { "command", command }
            };
        }

        private static string RegisterTarget()
        {
            string target = NewTarget();
            Assert.IsTrue(CommandQueueRegistry.Instance.Register(target));
            return target;
        }

        private static string NewTarget()
        {
            return "test-" + Guid.NewGuid().ToString("N");
        }
    }
}
