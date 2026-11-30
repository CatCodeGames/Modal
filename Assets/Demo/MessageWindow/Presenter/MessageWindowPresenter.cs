#nullable enable

namespace CatCode.Modals.MessageWindows
{
    internal sealed class MessageWindowPresenter : ModalPresenter<MessageWindowModel, IMessageWindowView>
    {
        private readonly bool _allowBack;

        public MessageWindowPresenter(
            MessageWindowModel model,
            IMessageWindowView view,
            bool allowBack = true)
            : base(model, view)
        {
            _allowBack = allowBack;
        }

        protected override void OnInit() => View.Render(Model);

        protected override void OnActivate()
        {
            View.ButtonClicked.Raised += SelectButton;
            View.CloseClicked.Raised += CloseByButton;
        }

        protected override void OnDeactivate()
        {
            View.ButtonClicked.Raised -= SelectButton;
            View.CloseClicked.Raised -= CloseByButton;
        }

        protected override bool OnBack()
        {
            if (!_allowBack)
                return false;

            CloseByUser();
            return true;
        }

        private void SelectButton(int index)
        {
            if (IsCloseRequested.Value || index < 0 || index >= Model.Buttons.Count)
                return;

            var button = Model.Buttons[index];
            if (button.CloseOnClick)
                RequestClose();

            button.OnClick?.Invoke();
        }

        private void CloseByButton()
        {
            if (IsCloseRequested.Value || !Model.ShowCloseButton)
                return;

            CloseByUser();
        }

        private void CloseByUser()
        {
            RequestClose();
            Model.OnClose?.Invoke();
        }
    }
}
