#nullable enable

using CatCode.EventPrimitives;

namespace CatCode.Modals.MessageWindows
{
    public interface IMessageWindowView : IModalView
    {
        IReadOnlyEventSource<int> ButtonClicked { get; }
        IReadOnlyEventSource CloseClicked { get; }

        void Render(MessageWindowModel model);
    }
}
