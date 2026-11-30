#nullable enable

using System;
using CatCode.EventPrimitives;

namespace CatCode.Modals.BusyWindows
{
    internal sealed class BusyWindowPresenter : ModalPresenter<BusyWindowModel, IBusyWindowView>
    {
        private IDisposable? _stateSub;
        private IDisposable? _remainingSub;

        public BusyWindowPresenter(BusyWindowModel model, IBusyWindowView view)
            : base(model, view)
        {
        }

        protected override void OnInit()
        {
            View.SetTitle(Model.Title);
            _stateSub = Model.State.AddListenerScoped(OnStateChanged);
            _remainingSub = Model.RemainingSeconds.AddListenerScoped(OnRemainingChanged);
            SyncViewAndBusy();
        }

        protected override void OnActivate()
        {
            View.StartClicked.Raised += OnStartClicked;
            View.CloseClicked.Raised += OnCloseClicked;
        }

        protected override void OnDeactivate()
        {
            View.StartClicked.Raised -= OnStartClicked;
            View.CloseClicked.Raised -= OnCloseClicked;
        }

        protected override bool OnBack()
        {
            CloseByUser();
            return true;
        }

        protected override void OnDispose()
        {
            _stateSub?.Dispose();
            _stateSub = null;

            _remainingSub?.Dispose();
            _remainingSub = null;

            Model.Cancel();
        }

        private void OnStartClicked()
        {
            if (IsCloseRequested.Value || Model.IsRunning)
                return;

            Model.Start();
        }

        private void OnCloseClicked()
        {
            if (IsCloseRequested.Value || Model.IsRunning)
                return;

            CloseByUser();
        }

        private void CloseByUser()
        {
            RequestClose();
            Model.OnClose?.Invoke();
        }

        private void OnStateChanged(BusyTaskState _) => SyncViewAndBusy();

        private void OnRemainingChanged(float remainingSeconds)
            => View.RenderState(Model.State.Value, remainingSeconds, Model.DurationSeconds);

        private void SyncViewAndBusy()
        {
            View.RenderState(Model.State.Value, Model.RemainingSeconds.Value, Model.DurationSeconds);
            SetBusy(Model.IsRunning);
        }
    }
}
