#nullable enable

using NUnit.Framework;

namespace CatCode.Modals.Tests
{
    public sealed class ModalInstanceTests
    {
        [Test]
        public void Dispose_ReturnsResourcesOnce()
        {
            var modal = new FakeModal("A");

            modal.Instance.Dispose();
            modal.Instance.Dispose();

            Assert.AreEqual(1, modal.Releases);
            Assert.AreEqual(1, modal.Presenter.Disposals);
        }

        [Test]
        public void Exposes_ShellAndPresenter()
        {
            var modal = new FakeModal("A");

            Assert.AreSame(modal.Shell, modal.Instance.Shell);
            Assert.AreSame(modal.Presenter, modal.Instance.Presenter);
        }
    }
}
