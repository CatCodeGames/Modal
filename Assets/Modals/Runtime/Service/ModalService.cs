#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using CatCode.EventPrimitives;
using Cysharp.Threading.Tasks;

namespace CatCode.Modals
{
    /// <summary>
    /// <para>Orchestrates modal open/close order via queue and sequential loop; per-window steps live in <see cref="ModalWindow"/>.</para>
    /// <para>Управляет порядком открытия и закрытия окон через очередь и последовательный цикл; шаги одного окна — в <see cref="ModalWindow"/>.</para>
    /// </summary>
    public sealed class ModalService : IModalService, IDisposable
    {
        private readonly IModalFactoryRegistry _factories;
        private readonly IModalStage _stage;
        private readonly Action<ModalWindow> _onCloseRequested;
        private readonly ModalQueue _queue = new();
        private readonly List<ModalWindow> _windows = new();
        private readonly EventValue<bool> _isActive = new(false);

        private CancellationTokenSource _forceCts = new();
        private bool _isLoopRunning;
        private bool _isDisposed;

        public IReadOnlyEventValue<bool> IsActive => _isActive;

        public ModalService(IModalFactoryRegistry factories, IModalStage stage)
        {
            _factories = factories;
            _stage = stage;
            _onCloseRequested = OnCloseRequested;
        }

        public ModalHandle Show<TRequest>(
            TRequest request,
            Action<ModalStatus>? onStatusChanged = null,
            ModalShowMode mode = ModalShowMode.Enqueue)
            where TRequest : IModalRequest
        {
            if (_isDisposed)
                throw new ObjectDisposedException(nameof(ModalService));

            var factory = _factories.Get<TRequest>();
            var window = new ModalWindow(
                _stage,
                ct => factory.RentAsync(request, ct),
                onStatusChanged,
                _onCloseRequested);

            _queue.Add(window, mode);
            _isActive.Value = true;
            window.MarkQueued();
            StartLoopIfIdle();

            return new ModalHandle(window);
        }

        public ModalBackResult TryHandleBack()
        {
            if (!_isActive.Value)
                return ModalBackResult.NotHandled;

            return FindActive()?.TryHandleBack() == true
                ? ModalBackResult.Handled
                : ModalBackResult.Blocked;
        }

        public void ClearQueue()
        {
            var queued = _queue.DrainAll();
            for (int i = 0; i < queued.Count; i++)
                queued[i].CloseNow(ModalCloseReason.QueueCleared);

            UpdateIsActive();
        }

        public void CloseAll()
        {
            ClearQueue();

            var windows = _windows.ToArray();
            for (int i = windows.Length - 1; i >= 0; i--)
                windows[i].RequestClose(ModalCloseReason.Handle);
        }

        public void ForceCloseAll() => CloseAllNow(ModalCloseReason.Force);

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            CloseAllNow(ModalCloseReason.Force);
            _forceCts.Dispose();
        }

        private void OnCloseRequested(ModalWindow window)
        {
            if (_queue.Remove(window))
            {
                window.CloseNow();
                UpdateIsActive();
                return;
            }

            StartLoopIfIdle();
        }

        private void StartLoopIfIdle()
        {
            if (!_isLoopRunning && !_isDisposed)
                RunLoopAsync().Forget();
        }

        private async UniTaskVoid RunLoopAsync()
        {
            _isLoopRunning = true;
            try
            {
                while (!_isDisposed)
                {
                    var ct = _forceCts.Token;
                    try
                    {
                        if (!await StepAsync(ct))
                            break;
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested)
                    {
                    }
                    catch (Exception ex)
                    {
                        HandleError(ex);
                    }
                }
            }
            finally
            {
                _isLoopRunning = false;
                UpdateIsActive();
            }

            void HandleError(Exception ex)
            {
                if (_windows.Find(static w => w.IsLoading) is { } failed)
                {
                    _windows.Remove(failed);
                    failed.CloseNow(ModalCloseReason.Failed);
                }
                else
                {
                    CloseAllNow(ModalCloseReason.Failed);
                }

                UniTask.FromException(ex).Forget();
            }
        }

        private async UniTask<bool> StepAsync(CancellationToken ct)
        {
            var active = FindActive();

            if (active is { IsCloseRequested: true })
            {
                await active.HideAsync(ct);
                _windows.Remove(active);
                active.CloseNow();
                return true;
            }

            bool hasOpen = _windows.Count > 0;
            if (!_queue.HasNext(hasOpen))
                return false;

            if (active is { IsBusy: true })
            {
                await active.WaitIdleAsync(ct);
                return true;
            }

            if (!_queue.TryTakeNext(hasOpen, out var next))
                return false;

            _windows.Add(next);
            await next.LoadAsync(ct);

            if (next.IsCloseRequested)
            {
                _windows.Remove(next);
                next.CloseNow();
                return true;
            }

            await next.ShowAsync(ct);
            return true;
        }

        private ModalWindow? FindActive()
        {
            for (int i = 0; i < _windows.Count; i++)
            {
                if (_windows[i].IsActiveOnStage)
                    return _windows[i];
            }

            return null;
        }

        private void CloseAllNow(ModalCloseReason reason)
        {
            if (_queue.Count == 0 && _windows.Count == 0)
                return;

            var oldCts = _forceCts;
            _forceCts = new CancellationTokenSource();

            var windows = _queue.DrainAll();
            windows.AddRange(_windows);
            _windows.Clear();

            oldCts.Cancel();
            oldCts.Dispose();
            _stage.Clear();

            for (int i = 0; i < windows.Count; i++)
                windows[i].CloseNow(reason);

            UpdateIsActive();
        }

        private void UpdateIsActive()
            => _isActive.Value = _queue.Count > 0 || _windows.Count > 0;
    }
}
