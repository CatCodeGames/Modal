#nullable enable

using System;
using System.Collections.Generic;
using CatCode.EventPrimitives;
using CatCode.Modals.BusyWindows;
using CatCode.Modals.MessageWindows;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCode.Modals.Demo
{
    public sealed class ModalDemoControlPanel : MonoBehaviour
    {
        private const int MaxLogLines = 6;

        [SerializeField] private Button _enqueueButton = null!;
        [SerializeField] private Button _pushAlertButton = null!;
        [SerializeField] private Button _pushCelebrationButton = null!;
        [SerializeField] private Button _pushBusyButton = null!;
        [SerializeField] private Button _lockedModalButton = null!;
        [SerializeField] private Button _closeAllButton = null!;
        [SerializeField] private Button _forceCloseAllButton = null!;
        [SerializeField] private TMP_Text _statusText = null!;
        [SerializeField] private TMP_Text _logText = null!;

        private readonly Queue<string> _logLines = new();

        private IModalService? _modalService;
        private IDisposable? _activeSubscription;
        private int _modalCounter;

        public void Initialize(IModalService modalService)
        {
            _modalService = modalService;
            _activeSubscription?.Dispose();
            _activeSubscription = modalService.IsActive.AddListenerScoped(RefreshStatus);

            RefreshStatus(modalService.IsActive.Value);
        }

        public void Log(string entry)
        {
            _logLines.Enqueue($"[{Time.unscaledTime:0.0}s] {entry}");
            while (_logLines.Count > MaxLogLines)
                _logLines.Dequeue();

            if (_logText != null)
                _logText.text = string.Join("\n", _logLines);
        }

        private void OnEnable()
        {
            if (_enqueueButton != null)
                _enqueueButton.onClick.AddListener(OnEnqueueClicked);
            if (_pushAlertButton != null)
                _pushAlertButton.onClick.AddListener(OnPushAlertClicked);
            if (_pushCelebrationButton != null)
                _pushCelebrationButton.onClick.AddListener(OnPushCelebrationClicked);
            if (_pushBusyButton != null)
                _pushBusyButton.onClick.AddListener(OnPushBusyClicked);
            if (_lockedModalButton != null)
                _lockedModalButton.onClick.AddListener(OnLockedModalClicked);
            if (_closeAllButton != null)
                _closeAllButton.onClick.AddListener(OnCloseAllClicked);
            if (_forceCloseAllButton != null)
                _forceCloseAllButton.onClick.AddListener(OnForceCloseAllClicked);
        }

        private void OnDisable()
        {
            if (_enqueueButton != null)
                _enqueueButton.onClick.RemoveListener(OnEnqueueClicked);
            if (_pushAlertButton != null)
                _pushAlertButton.onClick.RemoveListener(OnPushAlertClicked);
            if (_pushCelebrationButton != null)
                _pushCelebrationButton.onClick.RemoveListener(OnPushCelebrationClicked);
            if (_pushBusyButton != null)
                _pushBusyButton.onClick.RemoveListener(OnPushBusyClicked);
            if (_lockedModalButton != null)
                _lockedModalButton.onClick.RemoveListener(OnLockedModalClicked);
            if (_closeAllButton != null)
                _closeAllButton.onClick.RemoveListener(OnCloseAllClicked);
            if (_forceCloseAllButton != null)
                _forceCloseAllButton.onClick.RemoveListener(OnForceCloseAllClicked);
        }

        private void OnDestroy()
        {
            _activeSubscription?.Dispose();
            _activeSubscription = null;
        }

        private void OnEnqueueClicked() => ShowDialogModal(allowBack: true);

        private void OnPushAlertClicked() => ShowAlertModal();

        private void OnPushCelebrationClicked() => ShowCelebrationModal();

        private void OnPushBusyClicked() => ShowBusyModal();

        private void OnLockedModalClicked() => ShowDialogModal(allowBack: false);

        private void OnCloseAllClicked()
        {
            _modalService?.CloseAll();
            Log("CloseAll()");
        }

        private void OnForceCloseAllClicked()
        {
            _modalService?.ForceCloseAll();
            Log("ForceCloseAll()");
        }

        private void ShowDialogModal(bool allowBack)
        {
            if (_modalService == null)
                return;

            int id = ++_modalCounter;
            string title = allowBack
                ? $"Queued Dialog #{id}"
                : $"Locked Dialog #{id}";

            string message = allowBack
                ? "Opened via Enqueue (FIFO queue). If another modal is open, this one waits for its turn.\n\nUses the base MessageWindow MVP with Slide animation. Close via buttons, X, Esc, or outside click."
                : "Opened via Enqueue with Back input disabled (allowBack = false).\n\nNo X button, and Esc or outside clicks are ignored. Can only be closed by pressing Confirm or Force Close All.";

            var buttons = allowBack
                ? new[]
                {
                    new MessageWindowButton(
                        "Cancel",
                        onClick: () => Log($"#{id} [Dialog]: canceled"),
                        closeOnClick: true,
                        style: MessageButtonStyle.Default),
                    new MessageWindowButton(
                        "OK",
                        onClick: () => Log($"#{id} [Dialog]: confirmed"),
                        closeOnClick: true,
                        style: MessageButtonStyle.Primary)
                }
                : new[]
                {
                    new MessageWindowButton(
                        "Confirm",
                        onClick: () => Log($"#{id} [Locked]: confirmed"),
                        closeOnClick: true,
                        style: MessageButtonStyle.Primary)
                };

            string kind = allowBack ? "Dialog" : "Locked";
            var model = new MessageWindowModel(
                title,
                message,
                buttons,
                showCloseButton: allowBack,
                onClose: () => Log($"#{id} [{kind}]: closed by user"));

            _modalService.Show(
                new MessageWindowRequest(model, MessageWindowStyle.Default, allowBack),
                status => LogStatus(id, kind, status),
                ModalShowMode.Enqueue);
        }

        private void ShowAlertModal()
        {
            if (_modalService == null)
                return;

            int id = ++_modalCounter;
            var model = new MessageWindowModel(
                $"Alert #{id} (Pushed)",
                "Opened via Push - interrupts the current modal right away and restores it after close.\n\nSame Model, Presenter, and Factory as Dialog and Reward - only the Addressables prefab and Scale + Fade effect are swapped.",
                new MessageWindowButton(
                    "Got it",
                    onClick: () => Log($"#{id} [Alert]: confirmed"),
                    closeOnClick: true,
                    style: MessageButtonStyle.Primary),
                showCloseButton: true,
                onClose: () => Log($"#{id} [Alert]: closed by user"));

            _modalService.Show(
                new MessageWindowRequest(model, MessageWindowStyle.Alert),
                status => LogStatus(id, "Alert", status),
                ModalShowMode.Push);
        }

        private void ShowCelebrationModal()
        {
            if (_modalService == null)
                return;

            int id = ++_modalCounter;
            var model = new MessageWindowModel(
                $"Reward #{id} (Pushed)",
                "Opened via Push - appears on top immediately without waiting in the queue.\n\nSame MessageWindow code and Factory as Dialog and Alert - swapped to a celebration prefab with masked UI particles.",
                new MessageWindowButton(
                    "Claim",
                    onClick: () => Log($"#{id} [Reward]: claimed"),
                    closeOnClick: true,
                    style: MessageButtonStyle.Primary),
                showCloseButton: true,
                onClose: () => Log($"#{id} [Reward]: closed by user"));

            _modalService.Show(
                new MessageWindowRequest(model, MessageWindowStyle.Celebration),
                status => LogStatus(id, "Reward", status),
                ModalShowMode.Push);
        }

        private void ShowBusyModal()
        {
            if (_modalService == null)
                return;

            int id = ++_modalCounter;
            var model = new BusyWindowModel(
                title: $"Busy Task #{id} (Pushed)",
                durationSeconds: 4f,
                onStarted: () => Log($"#{id} [Busy]: task started (4s)"),
                onCompleted: () => Log($"#{id} [Busy]: task done"),
                onCanceled: () => Log($"#{id} [Busy]: task canceled"),
                onClose: () => Log($"#{id} [Busy]: closed by user"));

            _modalService.Show(
                new BusyWindowRequest(model),
                status => LogStatus(id, "Busy", status),
                ModalShowMode.Push);
        }

        private void LogStatus(int id, string kind, ModalStatus status)
        {
            string reason = status.CloseReason != ModalCloseReason.None
                ? $" ({status.CloseReason})"
                : string.Empty;
            Log($"#{id} [{kind}]: {status.Lifecycle}{reason}");
        }

        private void RefreshStatus(bool isActive)
        {
            if (_statusText != null)
                _statusText.text = $"IsActive: {isActive}";
        }
    }
}
