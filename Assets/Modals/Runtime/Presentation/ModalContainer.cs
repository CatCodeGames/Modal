#nullable enable

using UnityEngine;

namespace CatCode.Modals
{
    public abstract class ModalContainer<TView> : MonoBehaviour, IModalContainer<TView>
        where TView : class, IModalView
    {
        public abstract TView View { get; }
        public abstract IModalShell Shell { get; }

        IModalView IModalContainer.View => View;
    }
}
