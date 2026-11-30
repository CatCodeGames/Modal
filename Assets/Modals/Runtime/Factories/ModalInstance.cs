#nullable enable

using System;

namespace CatCode.Modals
{
    public sealed class ModalInstance : IModalInstance
    {
        private Action? _onDispose;

        public IModalShell Shell { get; }
        public IModalPresenter Presenter { get; }

        public ModalInstance(IModalShell shell, IModalPresenter presenter, Action onDispose)
        {
            Shell = shell;
            Presenter = presenter;
            _onDispose = onDispose;
        }

        public void Dispose()
        {
            var onDispose = _onDispose;
            if (onDispose is null)
                return;

            _onDispose = null;
            onDispose();
        }
    }
}
