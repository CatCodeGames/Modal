#nullable enable

using Cysharp.Threading.Tasks;
using NUnit.Framework;
using L = CatCode.Modals.ModalLifecycleState;

namespace CatCode.Modals.Tests
{
    public sealed class ServiceStateTests : ServiceTestBase
    {
        [Test]
        public void IsActive_FollowsWindows()
        {
            Assert.IsFalse(Service.IsActive.Value);

            var a = Show("A");
            var b = Show("B");
            Assert.IsTrue(Service.IsActive.Value);

            a.Dispose();
            Assert.IsTrue(Service.IsActive.Value, "B is open now");

            b.Dispose();
            Assert.IsFalse(Service.IsActive.Value);
        }

        [Test]
        public void IsActive_IsTrueWhileLoading()
        {
            Factory.Gate = new UniTaskCompletionSource();
            Show("A");

            Assert.IsTrue(Service.IsActive.Value);
        }

        [Test]
        public void Back_NotHandledWithoutWindows()
        {
            Assert.AreEqual(ModalBackResult.NotHandled, Service.TryHandleBack());
        }

        [Test]
        public void Back_HandledByTopWindow()
        {
            Show("A");
            Show("B", ModalShowMode.Push);

            Assert.AreEqual(ModalBackResult.Handled, Service.TryHandleBack());
            Assert.AreEqual(1, Modal("B").Presenter.BackCalls);
            Assert.AreEqual(0, Modal("A").Presenter.BackCalls);
        }

        [Test]
        public void Back_BlockedWhenPresenterRefuses()
        {
            Show("A");
            Modal("A").Presenter.HandlesBack = false;

            Assert.AreEqual(ModalBackResult.Blocked, Service.TryHandleBack());
        }

        [Test]
        public void Back_BlockedWhenShellIsNotInteractable()
        {
            Show("A");
            Modal("A").Shell.Interactable.Value = false;

            Assert.AreEqual(ModalBackResult.Blocked, Service.TryHandleBack());
            Assert.AreEqual(0, Modal("A").Presenter.BackCalls);
        }

        [Test]
        public void Back_BlockedAfterCloseRequested()
        {
            var handle = Show("A");
            Modal("A").Presenter.SetBusy(true);
            handle.Dispose();

            Assert.AreEqual(ModalBackResult.Blocked, Service.TryHandleBack());
            Assert.AreEqual(0, Modal("A").Presenter.BackCalls);
        }

        [Test]
        public void Back_BlockedWhileLoading()
        {
            Factory.Gate = new UniTaskCompletionSource();
            Show("A");
            Assert.AreEqual(ModalBackResult.Blocked, Service.TryHandleBack(), "loading");

            Factory.Gate.TrySetResult();
            Assert.AreEqual(ModalBackResult.Handled, Service.TryHandleBack(), "open");
            AssertLast("A", L.Open);
        }

        [Test]
        public void Back_BlockedWhileShowing()
        {
            Stage.ShowGate = new UniTaskCompletionSource();
            Show("A");

            Assert.AreEqual(ModalBackResult.Blocked, Service.TryHandleBack());
            Assert.AreEqual(0, Modal("A").Presenter.BackCalls);
        }
    }
}
