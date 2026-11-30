#nullable enable

using System;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using L = CatCode.Modals.ModalLifecycleState;
using R = CatCode.Modals.ModalCloseReason;

namespace CatCode.Modals.Tests
{
    public sealed class ServiceForceTests : ServiceTestBase
    {
        [Test]
        public void ForceCloseAll_ClosesEverything()
        {
            Show("A");
            Show("B", ModalShowMode.Push);
            Show("C");

            Service.ForceCloseAll();

            AssertLast("A", L.Closed, R.Force);
            AssertLast("B", L.Closed, R.Force);
            AssertLast("C", L.Closed, R.Force);
            Assert.AreEqual(1, Modal("A").Releases);
            Assert.AreEqual(1, Modal("B").Releases);
            Assert.IsFalse(Service.IsActive.Value);
            Assert.AreEqual(1, Stage.Clears);
        }

        [Test]
        public void ForceCloseAll_IgnoresBusy()
        {
            Show("A");
            Modal("A").Presenter.SetBusy(true);

            Service.ForceCloseAll();

            AssertLast("A", L.Closed, R.Force);
            Assert.AreEqual(1, Modal("A").Releases);
        }

        [Test]
        public void ForceCloseAll_KeepsEarlierReason()
        {
            var handle = Show("A");
            Modal("A").Presenter.SetBusy(true);
            handle.Dispose();

            Service.ForceCloseAll();

            AssertLast("A", L.Closed, R.Handle);
            Assert.AreEqual(1, Modal("A").Releases);
        }

        [Test]
        public void ForceCloseAll_DuringLoading()
        {
            Factory.Gate = new UniTaskCompletionSource();
            Show("A");

            Service.ForceCloseAll();

            AssertLast("A", L.Closed, R.Force);
            Assert.AreEqual(0, Factory.Rented.Count);
            Assert.IsFalse(Service.IsActive.Value);
        }

        [Test]
        public void ForceCloseAll_DuringLoading_ReleasesLateInstance()
        {
            Factory.Gate = new UniTaskCompletionSource();
            Factory.IgnoreCancel = true;
            Show("A");

            Service.ForceCloseAll();
            Factory.Gate.TrySetResult();

            AssertLast("A", L.Closed, R.Force);
            Assert.AreEqual(1, Modal("A").Releases, "The late instance must be returned");
            Assert.AreEqual(0, Modal("A").Presenter.Activations);
            Assert.AreEqual(string.Empty, Stage.Order);
        }

        [Test]
        public void ForceCloseAll_DuringShowing()
        {
            Stage.ShowGate = new UniTaskCompletionSource();
            Show("A");
            AssertLast("A", L.Showing);

            Service.ForceCloseAll();

            AssertLast("A", L.Closed, R.Force);
            Assert.AreEqual(1, Modal("A").Releases);
            Assert.AreEqual(0, Modal("A").Presenter.Activations);
        }

        [Test]
        public void ForceCloseAll_DuringHiding()
        {
            Stage.HideGate = new UniTaskCompletionSource();
            var handle = Show("A");
            handle.Dispose();
            AssertLast("A", L.Closing, R.Handle);

            Service.ForceCloseAll();

            AssertLast("A", L.Closed, R.Handle);
            Assert.AreEqual(1, Modal("A").Releases);
        }

        [Test]
        public void ForceCloseAll_ServiceStaysUsable()
        {
            Show("A");
            Service.ForceCloseAll();

            Show("B");

            AssertLast("B", L.Open);
            Assert.IsTrue(Service.IsActive.Value);
        }

        [Test]
        public void ClearQueue_ClosesOnlyWaiting()
        {
            Show("A");
            Show("B");
            Show("C");

            Service.ClearQueue();

            AssertLast("A", L.Open);
            AssertLast("B", L.Closed, R.QueueCleared);
            AssertLast("C", L.Closed, R.QueueCleared);
            Assert.IsTrue(Service.IsActive.Value);
        }

        [Test]
        public void CloseAll_ClosesSoftAndClearsQueue()
        {
            Show("A");
            Show("B", ModalShowMode.Push);
            Show("C");

            Service.CloseAll();

            AssertLast("C", L.Closed, R.QueueCleared);
            AssertLast("B", L.Closed, R.Handle);
            AssertLast("A", L.Closed, R.Handle);
            Assert.Less(Trace.IndexOf("B:Closed"), Trace.IndexOf("A:Closed"), "Top first");
            Assert.AreEqual(0, Stage.Clears, "Soft close must not clear the stage");
            Assert.IsFalse(Service.IsActive.Value);
        }

        [Test]
        public void Dispose_ClosesAndRejectsShow()
        {
            Show("A");

            Service.Dispose();
            Service.Dispose();

            AssertLast("A", L.Closed, R.Force);
            Assert.Throws<ObjectDisposedException>(() => Show("B"));
        }
    }
}
