#nullable enable

using System;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using L = CatCode.Modals.ModalLifecycleState;
using R = CatCode.Modals.ModalCloseReason;

namespace CatCode.Modals.Tests
{
    public sealed class ServiceFailureTests : ServiceTestBase
    {
        [Test]
        public void FactoryError_ClosesWithFailedAndReportsIt()
        {
            ErrorsExpected = true;
            var error = new InvalidOperationException("boom");
            Factory.Error = error;

            Show("A");

            AssertLast("A", L.Closed, R.Failed);
            Assert.AreEqual(new[] { error }, Errors);
            Assert.IsFalse(Service.IsActive.Value);
        }

        [Test]
        public void FactoryError_DoesNotStopQueue()
        {
            ErrorsExpected = true;
            Factory.Gate = new UniTaskCompletionSource();
            Factory.Error = new InvalidOperationException("boom");

            Show("A");
            Show("B");
            Factory.Gate.TrySetResult();

            AssertLast("A", L.Closed, R.Failed);
            AssertLast("B", L.Open);
        }

        [Test]
        public void ObserverError_DoesNotBreakLifecycle()
        {
            ErrorsExpected = true;
            var handle = Show("A", observer: _ => throw new InvalidOperationException("observer"));

            AssertLast("A", L.Open);
            Assert.IsNotEmpty(Errors);

            handle.Dispose();
            AssertLast("A", L.Closed, R.Handle);
        }

        [Test]
        public void Observer_MayCloseFromCallback()
        {
            Show("A", observer: status =>
            {
                if (status.Lifecycle == L.Open && status.CloseReason == R.None)
                    Service.CloseAll();
            });

            AssertLast("A", L.Closed, R.Handle);
            Assert.AreEqual(1, Modal("A").Releases);
        }

        [Test]
        public void Observer_MayShowFromCallback()
        {
            Show("A", observer: status =>
            {
                if (status.Lifecycle == L.Closed)
                    Show("B");
            });

            Service.CloseAll();

            AssertLast("B", L.Open);
        }
    }
}
