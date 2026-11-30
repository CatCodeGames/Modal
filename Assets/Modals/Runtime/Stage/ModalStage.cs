#nullable enable

using System.Threading;
using CatCode.StatefulEffects;
using Cysharp.Threading.Tasks;

namespace CatCode.Modals
{
    public sealed class ModalStage : IModalStage
    {
        private readonly ModalStageLayout _layout;
        private readonly SingleShellLayer _active;
        private readonly SingleShellLayer _transition;
        private readonly ShellStackLayer _passive;

        private CancellationTokenSource _cts = new();

        public ModalStage(ModalStageLayout layout)
        {
            _layout = layout;
            _active = new SingleShellLayer(layout.ActiveRoot);
            _transition = new SingleShellLayer(layout.TransitionRoot);
            _passive = new ShellStackLayer(layout.PassiveRoot);
            ResetStage();
        }

        public ModalStage(ModalStageView stageView)
            : this(stageView.Layout)
        {
        }

        public StageLayer GetLayer(IModalShell shell)
        {
            if (_active.Contains(shell))
                return StageLayer.Active;
            if (_transition.Contains(shell))
                return StageLayer.Transition;
            if (_passive.Contains(shell))
                return StageLayer.Passive;

            return StageLayer.None;
        }

        public async UniTask ShowAsync(IModalShell shell)
        {
            var ct = _cts.Token;

            if (_active.TryTake(out var covered))
            {
                _transition.Place(covered);
                PrepareActive(shell);
                covered.SetInteractable(false);

                await UniTask.WhenAll(
                    shell.DisplayEffect.ShowAsync(ct),
                    covered.FocusEffect.HideAsync(ct),
                    _layout.LayerCrossfadeEffect.ShowAsync(ct));

                ct.ThrowIfCancellationRequested();

                if (_transition.TryTake(out var moved))
                    _passive.Push(moved);

                _layout.LayerCrossfadeEffect.SetHidden();
            }
            else
            {
                PrepareActive(shell);

                await UniTask.WhenAll(
                    shell.DisplayEffect.ShowAsync(ct),
                    _layout.BackgroundFadeEffect.ShowAsync(ct));

                ct.ThrowIfCancellationRequested();
            }

            shell.SetInteractable(true);
        }

        public async UniTask HideAsync(IModalShell shell)
        {
            if (!_active.Contains(shell))
                return;

            var ct = _cts.Token;
            shell.SetInteractable(false);

            if (_passive.TryPop(out var restored))
            {
                _transition.Place(restored);
                restored.SetInteractable(false);
                _layout.LayerCrossfadeEffect.SetShown();

                await UniTask.WhenAll(
                    shell.DisplayEffect.HideAsync(ct),
                    restored.FocusEffect.ShowAsync(ct),
                    _layout.LayerCrossfadeEffect.HideAsync(ct));

                ct.ThrowIfCancellationRequested();

                if (_transition.TryTake(out var promoted))
                {
                    _active.Place(promoted);
                    promoted.SetInteractable(true);
                }
            }
            else
            {
                await UniTask.WhenAll(
                    shell.DisplayEffect.HideAsync(ct),
                    _layout.BackgroundFadeEffect.HideAsync(ct));

                ct.ThrowIfCancellationRequested();
                _active.TryTake(out _);
            }
        }

        public void Clear()
        {
            var oldCts = _cts;
            _cts = new CancellationTokenSource();
            oldCts.Cancel();
            oldCts.Dispose();

            _active.Clear(ResetShell);
            _transition.Clear(ResetShell);
            _passive.Clear(ResetShell);
            ResetStage();
        }

        private void PrepareActive(IModalShell shell)
        {
            _active.PlaceNormalized(shell);
            shell.GameObject.SetActive(true);
            shell.SetInteractable(false);
            shell.SetContext(new ModalShellContext(_layout.Viewport));
            shell.FocusEffect.SetShown();
            shell.DisplayEffect.SetHidden();
        }

        private void ResetStage()
        {
            if (IsAlive(_layout.BackgroundFadeEffect))
                _layout.BackgroundFadeEffect.SetHidden();

            if (IsAlive(_layout.LayerCrossfadeEffect))
                _layout.LayerCrossfadeEffect.SetHidden();
        }

        private static void ResetShell(IModalShell shell)
        {
            if (IsAlive(shell))
                shell.ResetState();
        }

        private static bool IsAlive(object? instance)
            => instance is not null && (instance is not UnityEngine.Object unityObj || unityObj != null);
    }
}
