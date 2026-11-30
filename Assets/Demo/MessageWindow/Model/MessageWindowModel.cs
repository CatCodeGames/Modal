#nullable enable

using System;
using System.Collections.Generic;

namespace CatCode.Modals.MessageWindows
{
    public sealed class MessageWindowModel
    {
        private static readonly MessageWindowButton[] DefaultButtons = { new("OK") };

        public string Title { get; }
        public string Message { get; }
        public IReadOnlyList<MessageWindowButton> Buttons { get; }
        public bool ShowCloseButton { get; }
        public Action? OnClose { get; }

        public MessageWindowModel(
            string title,
            string message,
            MessageWindowButton button,
            bool showCloseButton = true,
            Action? onClose = null)
            : this(title, message, new[] { button }, showCloseButton, onClose)
        {
        }

        public MessageWindowModel(
            string title,
            string message,
            IReadOnlyList<MessageWindowButton>? buttons = null,
            bool showCloseButton = true,
            Action? onClose = null)
        {
            Title = title;
            Message = message;
            Buttons = buttons is { Count: > 0 } ? buttons : DefaultButtons;
            ShowCloseButton = showCloseButton;
            OnClose = onClose;
        }
    }
}
