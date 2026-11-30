#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatCode.Modals
{
    internal sealed class ShellStackLayer
    {
        private readonly RectTransform _root;
        private readonly List<IModalShell> _items = new();

        public ShellStackLayer(RectTransform root) => _root = root;

        public bool Contains(IModalShell shell)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_items[i], shell))
                    return true;
            }

            return false;
        }

        public void Push(IModalShell shell)
        {
            _items.Add(shell);
            var target = shell.Transform;
            target.SetParent(_root, false);
            target.SetAsLastSibling();
        }

        public bool TryPop(out IModalShell shell)
        {
            if (_items.Count == 0)
            {
                shell = null!;
                return false;
            }

            int last = _items.Count - 1;
            shell = _items[last];
            _items.RemoveAt(last);
            return true;
        }

        public void Clear(Action<IModalShell> onReset)
        {
            if (_items.Count == 0)
                return;

            var snapshot = new List<IModalShell>(_items);
            _items.Clear();
            for (int i = snapshot.Count - 1; i >= 0; i--)
                onReset(snapshot[i]);
        }
    }
}
