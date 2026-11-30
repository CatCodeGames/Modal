#nullable enable

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace CatCode.Modals.Tests
{
    public sealed class ModalFactoryRegistryTests
    {
        [Test]
        public void Get_ReturnsRegisteredFactory()
        {
            var registry = new ModalFactoryRegistry();
            var factory = new FakeFactory();
            registry.Register<FakeRequest>(factory);

            Assert.AreSame(factory, registry.Get<FakeRequest>());
        }

        [Test]
        public void Register_RejectsSecondFactoryForSameRequest()
        {
            var registry = new ModalFactoryRegistry();
            registry.Register<FakeRequest>(new FakeFactory());

            Assert.Throws<InvalidOperationException>(() => registry.Register<FakeRequest>(new FakeFactory()));
        }

        [Test]
        public void Get_FailsFastForUnknownRequest()
        {
            var registry = new ModalFactoryRegistry();
            registry.Register<FakeRequest>(new FakeFactory());

            Assert.Throws<KeyNotFoundException>(() => registry.Get<OtherRequest>());
        }

        [Test]
        public void Show_FailsFastWithoutFactory()
        {
            using var service = new ModalService(new ModalFactoryRegistry(), new FakeStage());

            Assert.Throws<KeyNotFoundException>(() => service.Show(new FakeRequest("A")));
            Assert.IsFalse(service.IsActive.Value, "A rejected request must leave no trace");
        }
    }
}
