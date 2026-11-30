#nullable enable

using NUnit.Framework;

namespace CatCode.Modals.Tests
{
    public sealed class ModalQueueTests
    {
        private readonly FakeStage _stage = new();

        private ModalWindow Window() => new(_stage, _ => default, null, _ => { });

        [Test]
        public void Enqueue_IsFifo()
        {
            var queue = new ModalQueue();
            var a = Window();
            var b = Window();
            queue.Add(a, ModalShowMode.Enqueue);
            queue.Add(b, ModalShowMode.Enqueue);

            Assert.IsTrue(queue.TryTakeNext(false, out var first));
            Assert.IsTrue(queue.TryTakeNext(false, out var second));
            Assert.AreSame(a, first);
            Assert.AreSame(b, second);
            Assert.AreEqual(0, queue.Count);
        }

        [Test]
        public void Push_IsLifo()
        {
            var queue = new ModalQueue();
            var a = Window();
            var b = Window();
            queue.Add(a, ModalShowMode.Push);
            queue.Add(b, ModalShowMode.Push);

            Assert.IsTrue(queue.TryTakeNext(true, out var first));
            Assert.AreSame(b, first);
        }

        [Test]
        public void Push_GoesBeforeEnqueue()
        {
            var queue = new ModalQueue();
            var enqueued = Window();
            var pushed = Window();
            queue.Add(enqueued, ModalShowMode.Enqueue);
            queue.Add(pushed, ModalShowMode.Push);

            Assert.IsTrue(queue.TryTakeNext(false, out var first));
            Assert.AreSame(pushed, first);
        }

        [Test]
        public void Enqueue_IsHeldWhileWindowsAreOpen()
        {
            var queue = new ModalQueue();
            queue.Add(Window(), ModalShowMode.Enqueue);

            Assert.IsFalse(queue.HasNext(true));
            Assert.IsFalse(queue.TryTakeNext(true, out _));
            Assert.IsTrue(queue.HasNext(false));
        }

        [Test]
        public void Push_IsNotHeldByOpenWindows()
        {
            var queue = new ModalQueue();
            queue.Add(Window(), ModalShowMode.Push);

            Assert.IsTrue(queue.HasNext(true));
        }

        [Test]
        public void Remove_TakesWindowOutOnce()
        {
            var queue = new ModalQueue();
            var a = Window();
            queue.Add(a, ModalShowMode.Enqueue);

            Assert.IsTrue(queue.Remove(a));
            Assert.IsFalse(queue.Remove(a));
            Assert.AreEqual(0, queue.Count);
        }

        [Test]
        public void DrainAll_ReturnsShowOrderAndEmptiesQueue()
        {
            var queue = new ModalQueue();
            var e1 = Window();
            var p1 = Window();
            var p2 = Window();
            var e2 = Window();
            queue.Add(e1, ModalShowMode.Enqueue);
            queue.Add(p1, ModalShowMode.Push);
            queue.Add(p2, ModalShowMode.Push);
            queue.Add(e2, ModalShowMode.Enqueue);

            var drained = queue.DrainAll();

            Assert.AreEqual(new[] { p2, p1, e1, e2 }, drained);
            Assert.AreEqual(0, queue.Count);
        }
    }
}
