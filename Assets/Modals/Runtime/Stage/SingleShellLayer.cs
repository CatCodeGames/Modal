#nullable enable

using System;
using UnityEngine;

namespace CatCode.Modals
{
    internal sealed class SingleShellLayer
    {
        private readonly RectTransform _root;

        public IModalShell? Current { get; private set; }

        public SingleShellLayer(RectTransform root) => _root = root;

        public bool Contains(IModalShell shell) => ReferenceEquals(Current, shell);

        public void Place(IModalShell shell)
        {
            Current = shell;
            var target = shell.Transform;
            target.SetParent(_root, false);
            target.SetAsLastSibling();
        }

        public void PlaceNormalized(IModalShell shell)
        {
            Current = shell;
            var target = shell.Transform;
            NormalizeTransform(target);
            target.SetParent(_root, false);
            NormalizeTransform(target);
            target.SetAsLastSibling();
        }

        private static void NormalizeTransform(Transform target)
        {
            target.localRotation = Quaternion.identity;
            target.localScale = Vector3.one;

            if (target is RectTransform rect)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition3D = Vector3.zero;
                rect.sizeDelta = Vector2.zero;
            }
            else
            {
                target.localPosition = Vector3.zero;
            }
        }

        public bool TryTake(out IModalShell shell)
        {
            if (Current is null)
            {
                shell = null!;
                return false;
            }

            shell = Current;
            Current = null;
            return true;
        }

        public void Clear(Action<IModalShell> onReset)
        {
            if (TryTake(out var shell))
                onReset(shell);
        }
    }
}
