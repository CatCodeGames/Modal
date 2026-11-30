#nullable enable

using NUnit.Framework;
using L = CatCode.Modals.ModalLifecycleState;
using R = CatCode.Modals.ModalCloseReason;

namespace CatCode.Modals.Tests
{
    public sealed class ServiceCloseTests : ServiceTestBase
    {
        [Test]
        public void Handle_ClosesOpenWindow()
        {
            var handle = Show("A");
            handle.Dispose();

            Assert.AreEqual(
                new[]
                {
                    S(L.Queued), S(L.Loading), S(L.Showing), S(L.Open),
                    S(L.Open, R.Handle), S(L.Closing, R.Handle), S(L.Closed, R.Handle)
                },
                Log("A"));
            Assert.AreEqual(1, Modal("A").Releases);
            Assert.AreEqual(string.Empty, Stage.Order);
        }

        [Test]
        public void Presenter_ClosesWithSelf()
        {
            Show("A");
            Modal("A").Presenter.RequestClose();

            AssertLast("A", L.Closed, R.Self);
        }

        [Test]
        public void FirstReasonWins()
        {
            var handle = Show("A");
            var presenter = Modal("A").Presenter;
            presenter.SetBusy(true);

            presenter.RequestClose();
            handle.Dispose();
            presenter.SetBusy(false);

            AssertLast("A", L.Closed, R.Self);
        }

        [Test]
        public void Handle_IsSafeToDisposeTwiceOrDefault()
        {
            var handle = Show("A");
            handle.Dispose();
            handle.Dispose();
            default(ModalHandle).Dispose();

            AssertLast("A", L.Closed, R.Handle);
            Assert.AreEqual(1, Modal("A").Releases);
        }

        [Test]
        public void Queued_ClosesWithoutLoading()
        {
            Show("A");
            var queued = Show("B");
            queued.Dispose();

            AssertLast("B", L.Closed, R.Handle);
            Assert.AreEqual(1, Factory.Rented.Count);
        }

        [Test]
        public void Loading_ClosesWithoutShowing()
        {
            Factory.Gate = new Cysharp.Threading.Tasks.UniTaskCompletionSource();
            var handle = Show("A");
            AssertLast("A", L.Loading);

            handle.Dispose();
            AssertLast("A", L.Loading, R.Handle);

            Factory.Gate.TrySetResult();
            AssertLast("A", L.Closed, R.Handle);
            Assert.AreEqual(1, Modal("A").Releases);
            Assert.AreEqual(string.Empty, Stage.Order);
            CollectionAssert.DoesNotContain(Trace, "A:Showing");
        }

        [Test]
        public void PresenterAlreadyClosed_SkipsShowing()
        {
            Factory.OnRent = m => m.Presenter.RequestClose();
            Show("A");

            AssertLast("A", L.Closed, R.Self);
            CollectionAssert.DoesNotContain(Trace, "A:Showing");
        }

        [Test]
        public void Showing_ClosesWithoutActivation()
        {
            Stage.ShowGate = new Cysharp.Threading.Tasks.UniTaskCompletionSource();
            var handle = Show("A");
            AssertLast("A", L.Showing);

            handle.Dispose();
            Stage.ShowGate.TrySetResult();

            AssertLast("A", L.Closed, R.Handle);
            Assert.AreEqual(0, Modal("A").Presenter.Activations);
            CollectionAssert.DoesNotContain(Trace, "A:Open");
        }

        [Test]
        public void Busy_DelaysCloseUntilIdle()
        {
            var handle = Show("A");
            var presenter = Modal("A").Presenter;
            presenter.SetBusy(true);

            handle.Dispose();
            AssertLast("A", L.Open, R.Handle);
            Assert.IsFalse(presenter.IsActive, "Input is switched off at once");

            presenter.SetBusy(false);
            AssertLast("A", L.Closed, R.Handle);
        }

        [Test]
        public void CoveredWindow_ClosesAfterTopOne()
        {
            var a = Show("A");
            var b = Show("B", ModalShowMode.Push);

            a.Dispose();
            AssertLast("A", L.Open, R.Handle);

            b.Dispose();
            AssertLast("B", L.Closed, R.Handle);
            AssertLast("A", L.Closed, R.Handle);
            Assert.Less(Trace.IndexOf("B:Closed"), Trace.IndexOf("A:Closed"));
        }
    }
}
