#nullable enable

namespace CatCode.Modals.MessageWindows
{
    public readonly struct MessageWindowRequest : IModalRequest
    {
        public MessageWindowModel Model { get; }
        public MessageWindowStyle Style { get; }
        public bool AllowBack { get; }

        public MessageWindowRequest(
            MessageWindowModel model,
            MessageWindowStyle style = MessageWindowStyle.Default,
            bool allowBack = true)
        {
            Model = model;
            Style = style;
            AllowBack = allowBack;
        }
    }
}
