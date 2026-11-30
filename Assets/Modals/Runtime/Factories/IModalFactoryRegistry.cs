#nullable enable

namespace CatCode.Modals
{
    public interface IModalFactoryRegistry
    {
        void Register<TRequest>(IModalFactory<TRequest> factory)
            where TRequest : IModalRequest;

        IModalFactory<TRequest> Get<TRequest>()
            where TRequest : IModalRequest;
    }
}
