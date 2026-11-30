#nullable enable

namespace CatCode.Modals.BusyWindows
{
    public static class BusyWindowFactory
    {
        public static IModalFactory<BusyWindowRequest> Create(
            ModalContainerReference<BusyWindowContainer> prefabRef,
            AddressablesContainerLoader loader)
        {
            return new AddressablesModalFactory<BusyWindowRequest, BusyWindowContainer, IBusyWindowView>(
                prefabRef,
                loader,
                static (request, view) => new BusyWindowPresenter(request.Model, view));
        }
    }
}
