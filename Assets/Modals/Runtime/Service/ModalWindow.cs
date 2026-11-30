#nullable enable

using System;
using System.Threading;
using CatCode.EventPrimitives;
using Cysharp.Threading.Tasks;

namespace CatCode.Modals
{
    /// <summary>
    /// <para>Logical modal lifecycle owner: status, loading, <see cref="IModalInstance"/>, and presenter close subscription.</para>
    /// <para>Владелец жизненного цикла окна: статус, загрузка, <see cref="IModalInstance"/> и подписка на закрытие из Presenter.</para>
    /// </summary>
    internal sealed class ModalWindow
    {
        private readonly IModalStage _stage;
        private readonly Action<ModalWindow> _onCloseRequested;

        private Func<CancellationToken, UniTask<IModalInstance>>? _loader;
        private Action<ModalStatus>? _onStatusChanged;
        private IModalInstance? _instance;
        private IDisposable? _closeSub;
        private ModalStatus _status;

        internal bool IsCloseRequested => _status.CloseReason != ModalCloseReason.None;
        internal bool IsClosed => _status.Lifecycle == ModalLifecycleState.Closed;
        internal bool IsLoading => _status.Lifecycle == ModalLifecycleState.Loading;
        internal bool IsBusy => _instance is { } instance && instance.Presenter.IsBusy.Value;

        internal bool IsActiveOnStage
            => _instance is { } instance && _stage.GetLayer(instance.Shell) == StageLayer.Active;

        internal ModalWindow(
            IModalStage stage,
            Func<CancellationToken, UniTask<IModalInstance>> loader,
            Action<ModalStatus>? onStatusChanged,
            Action<ModalWindow> onCloseRequested)
        {
            _stage = stage;
            _loader = loader;
            _onStatusChanged = onStatusChanged;
            _onCloseRequested = onCloseRequested;
        }

        internal void MarkQueued() => SetLifecycle(ModalLifecycleState.Queued);

        internal async UniTask LoadAsync(CancellationToken ct)
        {
            SetLifecycle(ModalLifecycleState.Loading);
            ct.ThrowIfCancellationRequested();

            var instance = await _loader!(ct);
            if (ct.IsCancellationRequested)
            {
                instance.Dispose();
                ct.ThrowIfCancellationRequested();
            }

            _instance = instance;
            _closeSub = instance.Presenter.IsCloseRequested.AddListenerScoped(OnPresenterCloseRequested, invokeImmediately: true);
        }

        internal async UniTask ShowAsync(CancellationToken ct)
        {
            SetLifecycle(ModalLifecycleState.Showing);
            ct.ThrowIfCancellationRequested();

            await _stage.ShowAsync(_instance!.Shell);

            ct.ThrowIfCancellationRequested();
            if (IsCloseRequested)
                return;

            _instance.Presenter.Activate();
            SetLifecycle(ModalLifecycleState.Open);
        }

        internal async UniTask HideAsync(CancellationToken ct)
        {
            await WaitIdleAsync(ct);

            SetLifecycle(ModalLifecycleState.Closing);
            ct.ThrowIfCancellationRequested();

            await _stage.HideAsync(_instance!.Shell);

            ct.ThrowIfCancellationRequested();
        }

        internal UniTask WaitIdleAsync(CancellationToken ct)
        {
            var isBusy = _instance!.Presenter.IsBusy;
            return isBusy.Value
                ? isBusy.WaitAsync(static busy => !busy, ct)
                : UniTask.CompletedTask;
        }

        internal bool TryHandleBack()
            => _instance is { } instance
               && _status.Lifecycle == ModalLifecycleState.Open
               && !IsCloseRequested
               && instance.Shell.IsInteractable.Value
               && instance.Presenter.TryHandleBack();

        /// <summary>
        /// <para>Soft close request (handle, presenter, or service); first reason wins.</para>
        /// <para>Мягкий запрос закрытия (<see cref="ModalHandle"/>, Presenter или сервис); побеждает первая причина.</para>
        /// </summary>
        internal void RequestClose(ModalCloseReason reason)
        {
            if (IsClosed || IsCloseRequested)
                return;

            Publish(new ModalStatus(_status.Lifecycle, reason));

            try
            {
                if (_status.Lifecycle is ModalLifecycleState.Showing or ModalLifecycleState.Open)
                    _instance!.Presenter.Deactivate();
            }
            finally
            {
                _onCloseRequested(this);
            }
        }

        /// <summary>
        /// <para>Immediate close without animation: releases resources and publishes <see cref="ModalLifecycleState.Closed"/>.</para>
        /// <para>Мгновенное закрытие без анимации: освобождает ресурсы и публикует <see cref="ModalLifecycleState.Closed"/>.</para>
        /// </summary>
        internal void CloseNow(ModalCloseReason reasonIfNone = ModalCloseReason.None)
        {
            if (IsClosed)
                return;

            var reason = IsCloseRequested ? _status.CloseReason : reasonIfNone;

            _closeSub?.Dispose();
            _closeSub = null;
            _instance?.Dispose();
            _instance = null;
            _loader = null;

            Publish(new ModalStatus(ModalLifecycleState.Closed, reason));
            _onStatusChanged = null;
        }

        private void OnPresenterCloseRequested(bool requested)
        {
            if (requested)
                RequestClose(ModalCloseReason.Self);
        }

        private void SetLifecycle(ModalLifecycleState lifecycle)
        {
            if (!IsClosed)
                Publish(new ModalStatus(lifecycle, _status.CloseReason));
        }

        private void Publish(ModalStatus next)
        {
            if (next.Equals(_status))
                return;

            _status = next;

            try
            {
                _onStatusChanged?.Invoke(next);
            }
            catch (Exception ex)
            {
                UniTask.FromException(ex).Forget();
            }
        }
    }
}
