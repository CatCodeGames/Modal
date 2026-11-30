#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using CatCode.EventPrimitives;
using CatCode.StatefulEffects;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace CatCode.Modals.Tests
{
    public readonly struct FakeRequest : IModalRequest
    {
        public string Name { get; }
        public FakeRequest(string name) => Name = name;
    }

    public readonly struct OtherRequest : IModalRequest
    {
    }

    public sealed class FakeShell : IModalShell
    {
        public string Name { get; }
        public EventValue<bool> Interactable { get; } = new(true);

        public GameObject GameObject => null!;
        public Transform Transform => null!;
        public IShowHide DisplayEffect => null!;
        public IShowHide FocusEffect => null!;
        public IReadOnlyEventValue<bool> IsInteractable => Interactable;

        public FakeShell(string name) => Name = name;

        public void SetContext(in ModalShellContext context) { }
        public void SetInteractable(bool interactable) => Interactable.Value = interactable;
        public void ResetState() { }
    }

    public sealed class FakePresenter : IModalPresenter
    {
        private readonly EventValue<bool> _isBusy = new(false);
        private readonly EventValue<bool> _isCloseRequested = new(false);

        public bool IsActive { get; private set; }
        public IReadOnlyEventValue<bool> IsBusy => _isBusy;
        public IReadOnlyEventValue<bool> IsCloseRequested => _isCloseRequested;

        public int Activations { get; private set; }
        public int BackCalls { get; private set; }
        public int Disposals { get; private set; }
        public bool HandlesBack { get; set; } = true;

        public void SetBusy(bool isBusy) => _isBusy.Value = isBusy;
        public void RequestClose() => _isCloseRequested.Value = true;

        public void Initialize() { }

        public void Activate()
        {
            IsActive = true;
            Activations++;
        }

        public void Deactivate() => IsActive = false;

        public bool TryHandleBack()
        {
            BackCalls++;
            return HandlesBack;
        }

        public void Dispose()
        {
            Disposals++;
            _isBusy.Value = false;
        }
    }

    public sealed class FakeModal
    {
        public string Name { get; }
        public FakeShell Shell { get; }
        public FakePresenter Presenter { get; } = new();
        public ModalInstance Instance { get; }
        public int Releases { get; private set; }

        public FakeModal(string name)
        {
            Name = name;
            Shell = new FakeShell(name);
            Instance = new ModalInstance(Shell, Presenter, () =>
            {
                Releases++;
                Presenter.Dispose();
            });
        }
    }

    public sealed class FakeStage : IModalStage
    {
        private readonly List<FakeShell> _stack = new();
        private CancellationTokenSource _cts = new();

        public UniTaskCompletionSource? ShowGate { get; set; }
        public UniTaskCompletionSource? HideGate { get; set; }

        public int Clears { get; private set; }

        public string Order => string.Join(",", _stack.ConvertAll(static s => s.Name));

        public StageLayer GetLayer(IModalShell shell)
        {
            int index = _stack.IndexOf((FakeShell)shell);
            if (index < 0)
                return StageLayer.None;

            return index == _stack.Count - 1 ? StageLayer.Active : StageLayer.Passive;
        }

        public async UniTask ShowAsync(IModalShell shell)
        {
            _stack.Add((FakeShell)shell);
            if (ShowGate != null)
                await ShowGate.Task.AttachExternalCancellation(_cts.Token);
        }

        public async UniTask HideAsync(IModalShell shell)
        {
            if (GetLayer(shell) != StageLayer.Active)
                return;

            if (HideGate != null)
                await HideGate.Task.AttachExternalCancellation(_cts.Token);

            _stack.Remove((FakeShell)shell);
        }

        public void Clear()
        {
            Clears++;
            _stack.Clear();

            var old = _cts;
            _cts = new CancellationTokenSource();
            old.Cancel();
            old.Dispose();
        }
    }

    public sealed class FakeFactory : IModalFactory<FakeRequest>
    {
        public List<FakeModal> Rented { get; } = new();

        public UniTaskCompletionSource? Gate { get; set; }
        public bool IgnoreCancel { get; set; }
        public Exception? Error { get; set; }
        public Action<FakeModal>? OnRent { get; set; }

        public async UniTask<IModalInstance> RentAsync(FakeRequest request, CancellationToken ct)
        {
            if (Gate != null)
                await (IgnoreCancel ? Gate.Task : Gate.Task.AttachExternalCancellation(ct));

            if (Error is { } error)
            {
                Error = null;
                throw error;
            }

            var modal = new FakeModal(request.Name);
            Rented.Add(modal);
            OnRent?.Invoke(modal);
            return modal.Instance;
        }
    }
}
