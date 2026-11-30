#nullable enable

using UnityEngine;

namespace CatCode.Modals.MessageWindows
{
    public sealed class MessageWindowContainer : ModalContainer<IMessageWindowView>
    {
        [SerializeField] private MessageWindowView _view = null!;
        [SerializeField] private ModalShell _shell = null!;

        public override IMessageWindowView View => _view;
        public override IModalShell Shell => _shell;

#if UNITY_EDITOR
        private void Reset()
        {
            _shell = GetComponent<ModalShell>();
            _view = GetComponentInChildren<MessageWindowView>(true);
        }
#endif
    }
}
