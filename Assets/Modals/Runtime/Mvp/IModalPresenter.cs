#nullable enable

using System;
using CatCode.EventPrimitives;

namespace CatCode.Modals
{
    public interface IModalPresenter : IDisposable
    {
        bool IsActive { get; }
        IReadOnlyEventValue<bool> IsBusy { get; }
        IReadOnlyEventValue<bool> IsCloseRequested { get; }

        void Initialize();
        void Activate();
        void Deactivate();
        bool TryHandleBack();
    }
}
