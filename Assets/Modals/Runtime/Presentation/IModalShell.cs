#nullable enable

using CatCode.EventPrimitives;
using CatCode.StatefulEffects;
using UnityEngine;

namespace CatCode.Modals
{
    /// <summary>
    /// <para>Visual shell of a modal: controls interactability and show/focus effects.</para>
    /// <para>Визуальная оболочка окна: управляет интерактивностью и эффектами показа и фокуса.</para>
    /// </summary>
    public interface IModalShell
    {
        GameObject GameObject { get; }
        Transform Transform { get; }
        IShowHide DisplayEffect { get; }
        IShowHide FocusEffect { get; }
        IReadOnlyEventValue<bool> IsInteractable { get; }

        void SetContext(in ModalShellContext context);
        void SetInteractable(bool interactable);
        void ResetState();
    }
}
