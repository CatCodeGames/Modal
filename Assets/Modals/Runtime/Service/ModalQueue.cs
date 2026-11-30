#nullable enable

using System.Collections.Generic;

namespace CatCode.Modals
{
    internal sealed class ModalQueue
    {
        private readonly List<ModalWindow> _push = new();
        private readonly List<ModalWindow> _enqueue = new();

        internal int Count => _push.Count + _enqueue.Count;

        internal void Add(ModalWindow window, ModalShowMode mode)
        {
            if (mode == ModalShowMode.Push)
                _push.Add(window);
            else
                _enqueue.Add(window);
        }

        internal bool Remove(ModalWindow window)
            => _push.Remove(window) || _enqueue.Remove(window);

        internal bool HasNext(bool hasActiveWindows)
            => _push.Count > 0 || (!hasActiveWindows && _enqueue.Count > 0);

        internal bool TryTakeNext(bool hasActiveWindows, out ModalWindow window)
        {
            if (_push.Count > 0)
            {
                int last = _push.Count - 1;
                window = _push[last];
                _push.RemoveAt(last);
                return true;
            }

            if (!hasActiveWindows && _enqueue.Count > 0)
            {
                window = _enqueue[0];
                _enqueue.RemoveAt(0);
                return true;
            }

            window = null!;
            return false;
        }

        internal List<ModalWindow> DrainAll()
        {
            var result = new List<ModalWindow>(Count);
            for (int i = _push.Count - 1; i >= 0; i--)
                result.Add(_push[i]);
            result.AddRange(_enqueue);
            _push.Clear();
            _enqueue.Clear();
            return result;
        }
    }
}
