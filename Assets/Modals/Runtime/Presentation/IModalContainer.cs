#nullable enable

namespace CatCode.Modals
{
    public interface IModalContainer
    {
        IModalView View { get; }
        IModalShell Shell { get; }
    }

    public interface IModalContainer<out TView> : IModalContainer
        where TView : class, IModalView
    {
        new TView View { get; }
    }
}
