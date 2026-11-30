#nullable enable

using System.Collections.Generic;

namespace CatCode.Modals.MessageWindows
{
    public static class MessageWindowFactory
    {
        public static IModalFactory<MessageWindowRequest> Create(
            IReadOnlyDictionary<MessageWindowStyle, ModalContainerReference<MessageWindowContainer>> prefabs,
            AddressablesContainerLoader loader)
        {
            var map = new Dictionary<MessageWindowStyle, ModalContainerReference<MessageWindowContainer>>(prefabs);
            return new AddressablesModalFactory<MessageWindowRequest, MessageWindowContainer, IMessageWindowView>(
                request => map[request.Style],
                loader,
                static (request, view) => new MessageWindowPresenter(request.Model, view, request.AllowBack));
        }
    }
}
