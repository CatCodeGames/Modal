#nullable enable

using NUnit.Framework;
using L = CatCode.Modals.ModalLifecycleState;
using R = CatCode.Modals.ModalCloseReason;

namespace CatCode.Modals.Tests
{
    public sealed class ServiceOrderTests : ServiceTestBase
    {
        [Test]
        public void Show_RunsFullLifecycle()
        {
            Show("A");

            Assert.AreEqual(
                new[] { S(L.Queued), S(L.Loading), S(L.Showing), S(L.Open) },
                Log("A"));
            Assert.IsTrue(Modal("A").Presenter.IsActive);
            Assert.AreEqual("A", Stage.Order);
        }

        [Test]
        public void Enqueue_WaitsForOpenWindow()
        {
            Show("A");
            Show("B");

            AssertLast("B", L.Queued);
            Assert.AreEqual(1, Factory.Rented.Count);
        }

        [Test]
        public void Enqueue_IsFifo()
        {
            var a = Show("A");
            Show("B");
            var c = Show("C");

            a.Dispose();
            AssertLast("B", L.Open);
            AssertLast("C", L.Queued);

            c.Dispose();
            AssertLast("C", L.Closed, R.Handle);
            Assert.AreEqual(2, Factory.Rented.Count, "A queued window must close without loading");
        }

        [Test]
        public void Push_ShowsOnTopImmediately()
        {
            Show("A");
            Show("B", ModalShowMode.Push);

            AssertLast("B", L.Open);
            Assert.AreEqual("A,B", Stage.Order);
        }

        [Test]
        public void Push_WaitsForBusyTop()
        {
            Show("A");
            Modal("A").Presenter.SetBusy(true);

            Show("B", ModalShowMode.Push);
            AssertLast("B", L.Queued);

            Modal("A").Presenter.SetBusy(false);
            AssertLast("B", L.Open);
        }

        [Test]
        public void Push_IsLifo()
        {
            Show("A");
            Modal("A").Presenter.SetBusy(true);

            Show("B", ModalShowMode.Push);
            Show("C", ModalShowMode.Push);
            Modal("A").Presenter.SetBusy(false);

            Assert.AreEqual("A,C,B", Stage.Order);
        }

        [Test]
        public void Push_GoesBeforeEnqueued()
        {
            Show("A");
            Modal("A").Presenter.SetBusy(true);

            Show("B");
            Show("C", ModalShowMode.Push);
            Modal("A").Presenter.SetBusy(false);

            Assert.AreEqual("A,C", Stage.Order);
            AssertLast("B", L.Queued);
        }
    }
}
