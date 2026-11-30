#nullable enable

using UnityEngine;

namespace CatCode.Modals
{
    /// <summary>
    /// <para>Stage runtime context passed to a modal shell before showing (viewport bounds, etc.).</para>
    /// <para>Контекст сцены, передаваемый оболочке окна перед показом (границы Viewport и т.д.).</para>
    /// </summary>
    public readonly struct ModalShellContext
    {
        public RectTransform Viewport { get; }

        public ModalShellContext(RectTransform viewport) => Viewport = viewport;
    }
}
