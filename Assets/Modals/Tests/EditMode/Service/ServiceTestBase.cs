#nullable enable

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

namespace CatCode.Modals.Tests
{
    public abstract class ServiceTestBase
    {
        private readonly Dictionary<string, List<ModalStatus>> _logs = new();

        protected FakeStage Stage = null!;
        protected FakeFactory Factory = null!;
        protected ModalService Service = null!;

        protected List<string> Trace = null!;
        protected List<Exception> Errors = null!;
        protected bool ErrorsExpected;

        [SetUp]
        public void SetUp()
        {
            _logs.Clear();
            Trace = new List<string>();
            Errors = new List<Exception>();
            ErrorsExpected = false;

            Stage = new FakeStage();
            Factory = new FakeFactory();
            var registry = new ModalFactoryRegistry();
            registry.Register<FakeRequest>(Factory);
            Service = new ModalService(registry, Stage);

            UniTaskScheduler.UnobservedTaskException += Errors.Add;
        }

        [TearDown]
        public void TearDown()
        {
            Service.Dispose();
            UniTaskScheduler.UnobservedTaskException -= Errors.Add;

            if (!ErrorsExpected)
                Assert.IsEmpty(Errors, "Unexpected unobserved exceptions.");
        }

        protected ModalHandle Show(
            string name,
            ModalShowMode mode = ModalShowMode.Enqueue,
            Action<ModalStatus>? observer = null)
        {
            var log = Log(name);
            return Service.Show(
                new FakeRequest(name),
                status =>
                {
                    log.Add(status);
                    Trace.Add($"{name}:{status.Lifecycle}");
                    observer?.Invoke(status);
                },
                mode);
        }

        protected List<ModalStatus> Log(string name)
        {
            if (!_logs.TryGetValue(name, out var log))
                _logs[name] = log = new List<ModalStatus>();
            return log;
        }

        protected ModalStatus Last(string name)
        {
            var log = Log(name);
            return log.Count > 0 ? log[log.Count - 1] : default;
        }

        protected FakeModal Modal(string name)
            => Factory.Rented.Find(m => m.Name == name) ?? throw new AssertionException($"'{name}' was not rented.");

        protected static ModalStatus S(ModalLifecycleState lifecycle, ModalCloseReason reason = ModalCloseReason.None)
            => new(lifecycle, reason);

        protected void AssertLast(string name, ModalLifecycleState lifecycle, ModalCloseReason reason = ModalCloseReason.None)
            => Assert.AreEqual(S(lifecycle, reason), Last(name), name);
    }
}
