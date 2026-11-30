#nullable enable

using System;
using System.Diagnostics;
using System.Threading;
using CatCode.EventPrimitives;
using Cysharp.Threading.Tasks;

namespace CatCode.Modals.BusyWindows
{
    public sealed class BusyWindowModel
    {
        private readonly EventValue<BusyTaskState> _state = new(BusyTaskState.Ready);
        private readonly EventValue<float> _remainingSeconds = new(0f);

        private CancellationTokenSource? _cts;

        public string Title { get; }
        public float DurationSeconds { get; }
        public Action? OnStarted { get; }
        public Action? OnCompleted { get; }
        public Action? OnCanceled { get; }
        public Action? OnClose { get; }

        public IReadOnlyEventValue<BusyTaskState> State => _state;
        public IReadOnlyEventValue<float> RemainingSeconds => _remainingSeconds;
        public bool IsRunning => _state.Value == BusyTaskState.Running;

        public BusyWindowModel(
            string title,
            float durationSeconds = 4f,
            Action? onStarted = null,
            Action? onCompleted = null,
            Action? onCanceled = null,
            Action? onClose = null)
        {
            Title = title;
            DurationSeconds = Math.Max(0f, durationSeconds);
            OnStarted = onStarted;
            OnCompleted = onCompleted;
            OnCanceled = onCanceled;
            OnClose = onClose;
        }

        public void Start()
        {
            if (IsRunning)
                return;

            var cts = new CancellationTokenSource();
            _cts = cts;

            _remainingSeconds.Value = DurationSeconds;
            _state.Value = BusyTaskState.Running;
            OnStarted?.Invoke();

            RunTimerAsync(cts).Forget();
        }

        public void Cancel()
        {
            var cts = _cts;
            if (cts == null)
                return;

            _cts = null;
            bool wasRunning = IsRunning;

            cts.Cancel();
            cts.Dispose();

            if (!wasRunning)
                return;

            _remainingSeconds.Value = 0f;
            _state.Value = BusyTaskState.Ready;
            OnCanceled?.Invoke();
        }

        private async UniTaskVoid RunTimerAsync(CancellationTokenSource cts)
        {
            var ct = cts.Token;
            var stopwatch = Stopwatch.StartNew();

            try
            {
                while (!ct.IsCancellationRequested)
                {
                    float remaining = Math.Max(0f, DurationSeconds - (float)stopwatch.Elapsed.TotalSeconds);
                    _remainingSeconds.Value = remaining;

                    if (remaining <= 0f)
                        break;

                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (!ReferenceEquals(_cts, cts))
                return;

            _cts = null;
            cts.Dispose();

            _remainingSeconds.Value = 0f;
            _state.Value = BusyTaskState.Completed;
            OnCompleted?.Invoke();
        }
    }
}
