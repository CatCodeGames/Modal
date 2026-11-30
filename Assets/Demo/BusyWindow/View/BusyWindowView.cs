#nullable enable

using System.Globalization;
using CatCode.EventPrimitives;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCode.Modals.BusyWindows
{
    public sealed class BusyWindowView : MonoBehaviour, IBusyWindowView
    {
        [SerializeField] private TMP_Text _title = null!;
        [SerializeField] private TMP_Text _statusBadge = null!;
        [SerializeField] private Image _statusBadgeBackground = null!;
        [SerializeField] private RectTransform _progressFill = null!;
        [SerializeField] private TMP_Text _message = null!;
        [SerializeField] private Button _startButton = null!;
        [SerializeField] private TMP_Text _startButtonLabel = null!;
        [SerializeField] private Button _closeButton = null!;
        [SerializeField] private Button _headerCloseButton = null!;
        [SerializeField] private Color _readyBadgeColor = new(0.16f, 0.34f, 0.42f, 1f);
        [SerializeField] private Color _busyBadgeColor = new(0.85f, 0.47f, 0.02f, 1f);
        [SerializeField] private Color _doneBadgeColor = new(0.06f, 0.65f, 0.48f, 1f);

        private readonly EventSource _startClicked = new();
        private readonly EventSource _closeClicked = new();

        public IReadOnlyEventSource StartClicked => _startClicked;
        public IReadOnlyEventSource CloseClicked => _closeClicked;

        public void SetTitle(string title) => _title.text = title;

        public void RenderState(BusyTaskState state, float remainingSeconds, float durationSeconds)
        {
            bool isBusy = state == BusyTaskState.Running;
            string durationLabel = durationSeconds.ToString("0.#", CultureInfo.InvariantCulture);

            switch (state)
            {
                case BusyTaskState.Running:
                {
                    string remainingLabel = remainingSeconds.ToString("0.0", CultureInfo.InvariantCulture);
                    float progress = durationSeconds > 0f
                        ? Mathf.Clamp01(1f - remainingSeconds / durationSeconds)
                        : 1f;

                    _statusBadge.text = $"BUSY · {remainingLabel}s";
                    _statusBadgeBackground.color = _busyBadgeColor;
                    _message.text = "Busy (IsBusy = true)... Closing, Back, and new modals wait until the timer ends. Only Force Close All cancels it now.";
                    _startButtonLabel.text = $"Busy ({remainingLabel}s)...";
                    SetProgress(progress);
                    break;
                }
                case BusyTaskState.Completed:
                {
                    _statusBadge.text = "DONE · FREE";
                    _statusBadgeBackground.color = _doneBadgeColor;
                    _message.text = "Task done (IsBusy = false)! This window is unlocked now - you can close it or run the task again.";
                    _startButtonLabel.text = $"Run Again ({durationLabel}s)";
                    SetProgress(1f);
                    break;
                }
                default:
                {
                    _statusBadge.text = "READY";
                    _statusBadgeBackground.color = _readyBadgeColor;
                    _message.text = $"Opened via Push (separate BusyWindow MVP).\nPress Start to run a {durationLabel}s task. While busy, closing and new modals wait until done.";
                    _startButtonLabel.text = $"Start ({durationLabel}s)";
                    SetProgress(0f);
                    break;
                }
            }

            _startButton.interactable = !isBusy;
            _closeButton.interactable = !isBusy;
            _headerCloseButton.interactable = !isBusy;
        }

        private void Awake()
        {
            _startButton.onClick.AddListener(OnStartClicked);
            _closeButton.onClick.AddListener(OnCloseClicked);
            _headerCloseButton.onClick.AddListener(OnCloseClicked);
        }

        private void OnDestroy()
        {
            if (_startButton != null)
                _startButton.onClick.RemoveListener(OnStartClicked);
            if (_closeButton != null)
                _closeButton.onClick.RemoveListener(OnCloseClicked);
            if (_headerCloseButton != null)
                _headerCloseButton.onClick.RemoveListener(OnCloseClicked);
        }

        private void SetProgress(float progress)
        {
            _progressFill.anchorMin = Vector2.zero;
            _progressFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            _progressFill.offsetMin = Vector2.zero;
            _progressFill.offsetMax = Vector2.zero;
        }

        private void OnStartClicked() => _startClicked.Raise();
        private void OnCloseClicked() => _closeClicked.Raise();
    }
}
