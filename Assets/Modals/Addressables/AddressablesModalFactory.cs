#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace CatCode.Modals
{
    public sealed class AddressablesModalFactory<TRequest, TContainer, TView> : IModalFactory<TRequest>
        where TRequest : IModalRequest
        where TContainer : class, IModalContainer<TView>
        where TView : class, IModalView
    {
        private readonly Func<TRequest, ModalContainerReference<TContainer>> _prefabSelector;
        private readonly AddressablesContainerLoader _loader;
        private readonly Func<TRequest, TView, IModalPresenter> _presenterFactory;

        public AddressablesModalFactory(
            ModalContainerReference<TContainer> prefabRef,
            AddressablesContainerLoader loader,
            Func<TRequest, TView, IModalPresenter> presenterFactory)
            : this(_ => prefabRef, loader, presenterFactory)
        {
        }

        public AddressablesModalFactory(
            Func<TRequest, ModalContainerReference<TContainer>> prefabSelector,
            AddressablesContainerLoader loader,
            Func<TRequest, TView, IModalPresenter> presenterFactory)
        {
            _prefabSelector = prefabSelector;
            _loader = loader;
            _presenterFactory = presenterFactory;
        }

        public async UniTask<IModalInstance> RentAsync(TRequest request, CancellationToken ct)
        {
            var prefabRef = _prefabSelector(request);
            var (container, releaseContainer) = await _loader.LoadAsync(prefabRef, ct);
            IModalPresenter? presenter = null;
            try
            {
                ct.ThrowIfCancellationRequested();

                presenter = _presenterFactory(request, container.View);
                presenter.Initialize();
                ct.ThrowIfCancellationRequested();

                return new ModalInstance(container.Shell, presenter, Release);
            }
            catch
            {
                Release();
                throw;
            }

            void Release()
            {
                try
                {
                    presenter?.Dispose();
                }
                finally
                {
                    releaseContainer();
                }
            }
        }
    }
}
