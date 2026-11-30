#nullable enable

using System;
using CatCode.StatefulEffects;
using LitMotion;
using UnityEngine;

namespace CatCode.Modals.Demo
{
    public sealed class ScaleFadeShowHide : CallbackShowHide
    {
        [SerializeField] private RectTransform _panel = null!;
        [SerializeField] private CanvasGroup _canvasGroup = null!;
        [SerializeField, Min(0f)] private float _duration = 0.3f;
        [SerializeField, Range(0.2f, 1.5f)] private float _hiddenScale = 0.85f;
        [SerializeField] private Ease _ease = Ease.OutCubic;

        private Vector3 _shownScale = Vector3.one;
        private MotionHandle _motion;

        protected override void OnInitialize() => _shownScale = _panel.localScale;

        protected override void OnShow(ShowHideState from, Action completed)
        {
            float startProgress = from is ShowHideState.Hidden or ShowHideState.None ? 0f : _canvasGroup.alpha;
            Animate(startProgress, 1f, completed);
        }

        protected override void OnHide(ShowHideState from, Action completed)
        {
            float startProgress = from is ShowHideState.Shown or ShowHideState.None ? 1f : _canvasGroup.alpha;
            Animate(startProgress, 0f, completed);
        }

        protected override void OnSetShown(ShowHideState from)
        {
            _motion.TryCancel();
            Apply(1f);
        }

        protected override void OnSetHidden(ShowHideState from)
        {
            _motion.TryCancel();
            Apply(0f);
        }

        protected override void OnStop(ShowHideState from) => _motion.TryCancel();

        private void Animate(float startProgress, float endProgress, Action completed)
        {
            _motion.TryCancel();

            float from = Mathf.Clamp01(startProgress);
            float to = Mathf.Clamp01(endProgress);

            if (_duration <= 0f || !Application.isPlaying || Mathf.Approximately(from, to))
            {
                Apply(to);
                completed();
                return;
            }

            Apply(from);
            _motion = LMotion.Create(from, to, _duration)
                .WithEase(_ease)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(completed)
                .Bind(this, static (progress, self) => self.Apply(progress))
                .AddTo(gameObject);
        }

        private void Apply(float progress)
        {
            float scaleFactor = Mathf.LerpUnclamped(_hiddenScale, 1f, progress);
            _panel.localScale = _shownScale * scaleFactor;
            _canvasGroup.alpha = Mathf.Clamp01(progress);
        }
    }
}
