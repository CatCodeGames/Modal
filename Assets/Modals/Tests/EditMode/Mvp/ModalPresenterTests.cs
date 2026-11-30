#nullable enable

using System;
using System.Collections.Generic;
using CatCode.EventPrimitives;
using NUnit.Framework;

namespace CatCode.Modals.Tests
{
    public sealed class ModalPresenterTests
    {
        private sealed class FakeView : IModalView
        {
        }

        private sealed class TestPresenter : ModalPresenter<object, FakeView>
        {
            public List<string> Calls { get; } = new();
            public bool BackResult { get; set; } = true;

            public TestPresenter() : base(new object(), new FakeView())
            {
            }

            public void Close() => RequestClose();
            public void Busy(bool isBusy) => SetBusy(isBusy);

            protected override void OnInit() => Calls.Add("init");
            protected override void OnActivate() => Calls.Add("activate");
            protected override void OnDeactivate() => Calls.Add("deactivate");
            protected override void OnDispose() => Calls.Add("dispose");
            protected override bool OnBack() => BackResult;
        }

        private static TestPresenter Active()
        {
            var presenter = new TestPresenter();
            presenter.Initialize();
            presenter.Activate();
            return presenter;
        }

        [Test]
        public void Activate_RequiresInitialize()
        {
            var presenter = new TestPresenter();

            Assert.Throws<InvalidOperationException>(presenter.Activate);
        }

        [Test]
        public void Initialize_WorksOnce()
        {
            var presenter = new TestPresenter();
            presenter.Initialize();

            Assert.Throws<InvalidOperationException>(presenter.Initialize);
        }

        [Test]
        public void ActivateDeactivate_AreIdempotent()
        {
            var presenter = Active();

            presenter.Activate();
            presenter.Deactivate();
            presenter.Deactivate();

            CollectionAssert.AreEqual(new[] { "init", "activate", "deactivate" }, presenter.Calls);
        }

        [Test]
        public void RequestClose_RaisesOnce()
        {
            var presenter = Active();
            int raised = 0;
            using var sub = presenter.IsCloseRequested.AddListenerScoped(_ => raised++);

            presenter.Close();
            presenter.Close();

            Assert.IsTrue(presenter.IsCloseRequested.Value);
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void Back_NeedsActiveIdleAndOpenPresenter()
        {
            var inactive = new TestPresenter();
            inactive.Initialize();
            Assert.IsFalse(inactive.TryHandleBack(), "inactive");

            var presenter = Active();
            Assert.IsTrue(presenter.TryHandleBack(), "active");

            presenter.BackResult = false;
            Assert.IsFalse(presenter.TryHandleBack(), "OnBack refuses");

            presenter.BackResult = true;
            presenter.Busy(true);
            Assert.IsFalse(presenter.TryHandleBack(), "busy");

            presenter.Busy(false);
            presenter.Close();
            Assert.IsFalse(presenter.TryHandleBack(), "close requested");
        }

        [Test]
        public void Dispose_ReleasesOnceAndClearsBusy()
        {
            var presenter = Active();
            presenter.Busy(true);

            presenter.Dispose();
            presenter.Dispose();

            CollectionAssert.AreEqual(new[] { "init", "activate", "deactivate", "dispose" }, presenter.Calls);
            Assert.IsFalse(presenter.IsBusy.Value);
        }

        [Test]
        public void Disposed_IgnoresFurtherCommands()
        {
            var presenter = Active();
            presenter.Dispose();

            presenter.Activate();
            presenter.Close();
            presenter.Busy(true);

            Assert.IsFalse(presenter.IsActive);
            Assert.IsFalse(presenter.IsCloseRequested.Value);
            Assert.IsFalse(presenter.IsBusy.Value);
            Assert.Throws<ObjectDisposedException>(presenter.Initialize);
        }
    }
}
