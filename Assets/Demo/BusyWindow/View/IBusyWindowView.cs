#nullable enable

using CatCode.EventPrimitives;

namespace CatCode.Modals.BusyWindows
{
    public interface IBusyWindowView : IModalView
    {
        IReadOnlyEventSource StartClicked { get; }
        IReadOnlyEventSource CloseClicked { get; }

        void SetTitle(string title);
        void RenderState(BusyTaskState state, float remainingSeconds, float durationSeconds);
    }
}
