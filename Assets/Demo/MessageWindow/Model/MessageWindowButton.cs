#nullable enable

using System;

namespace CatCode.Modals.MessageWindows
{
    public readonly struct MessageWindowButton
    {
        public string Label { get; }
        public Action? OnClick { get; }
        public bool CloseOnClick { get; }
        public MessageButtonStyle Style { get; }

        public MessageWindowButton(
            string label,
            Action? onClick = null,
            bool closeOnClick = true,
            MessageButtonStyle style = MessageButtonStyle.Default)
        {
            Label = label;
            OnClick = onClick;
            CloseOnClick = closeOnClick;
            Style = style;
        }
    }
}
