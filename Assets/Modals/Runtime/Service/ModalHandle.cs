#nullable enable

using System;

namespace CatCode.Modals
{
    public readonly struct ModalHandle : IDisposable
    {
        private readonly ModalWindow? _window;

        internal ModalHandle(ModalWindow window) => _window = window;

        public void Dispose() => _window?.RequestClose(ModalCloseReason.Handle);
    }
}
