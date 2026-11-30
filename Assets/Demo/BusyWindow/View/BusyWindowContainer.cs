#nullable enable

using UnityEngine;

namespace CatCode.Modals.BusyWindows
{
    public sealed class BusyWindowContainer : ModalContainer<IBusyWindowView>
    {
        [SerializeField] private BusyWindowView _view = null!;
        [SerializeField] private ModalShell _shell = null!;

        public override IBusyWindowView View => _view;
        public override IModalShell Shell => _shell;

#if UNITY_EDITOR
        private void Reset()
        {
            _shell = GetComponent<ModalShell>();
            _view = GetComponentInChildren<BusyWindowView>(true);
        }
#endif
    }
}
