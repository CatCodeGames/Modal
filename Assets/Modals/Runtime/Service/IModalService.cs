#nullable enable

using System;
using CatCode.EventPrimitives;

namespace CatCode.Modals
{
    /// <summary>
    /// <para>Synchronous modal service with queue (Enqueue), priority stack (Push), and <see cref="ModalHandle"/>.</para>
    /// <para>Синхронный сервис модальных окон с очередью (Enqueue), стеком (Push) и <see cref="ModalHandle"/>.</para>
    /// </summary>
    public interface IModalService
    {
        IReadOnlyEventValue<bool> IsActive { get; }

        ModalHandle Show<TRequest>(
            TRequest request,
            Action<ModalStatus>? onStatusChanged = null,
            ModalShowMode mode = ModalShowMode.Enqueue)
            where TRequest : IModalRequest;

        ModalBackResult TryHandleBack();

        void ClearQueue();
        void CloseAll();
        void ForceCloseAll();
    }
}
