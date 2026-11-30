#nullable enable

using System;

namespace CatCode.Modals
{
    /// <summary>
    /// <para>Rented modal instance (<see cref="Shell"/>, <see cref="Presenter"/>); idempotent <see cref="IDisposable.Dispose"/> releases resources.</para>
    /// <para>Экземпляр окна (<see cref="Shell"/>, <see cref="Presenter"/>); идемпотентный <see cref="IDisposable.Dispose"/> освобождает ресурсы.</para>
    /// </summary>
    public interface IModalInstance : IDisposable
    {
        IModalShell Shell { get; }
        IModalPresenter Presenter { get; }
    }
}
