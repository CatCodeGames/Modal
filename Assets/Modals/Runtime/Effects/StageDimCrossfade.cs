#nullable enable

using System;
using CatCode.StatefulEffects;
using LitMotion;
using UnityEngine;

namespace CatCode.Modals
{
    public sealed class StageDimCrossfade : CallbackShowHide
    {
        [SerializeField] private CanvasGroup _frontFade = null!;
        [SerializeField] private CanvasGroup _backFade = null!;
        [SerializeField, Min(0f)] private float _duration = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _targetAlpha = 0.6f;
        [SerializeField] private Ease _ease = Ease.Linear;

        private MotionHandle _motion;

        protected override void OnShow(ShowHideState from, Action completed)
        {
            float start = from is ShowHideState.Hidden or ShowHideState.None ? 0f : _frontFade.alpha;
            Fade(start, _targetAlpha, completed);
        }

        protected override void OnHide(ShowHideState from, Action completed)
        {
            float start = from is ShowHideState.Shown or ShowHideState.None ? _targetAlpha : _frontFade.alpha;
            Fade(start, 0f, completed);
        }

        protected override void OnSetShown(ShowHideState from) => SetImmediate(_targetAlpha);

        protected override void OnSetHidden(ShowHideState from) => SetImmediate(0f);

        protected override void OnStop(ShowHideState from) => _motion.TryCancel();

        private void SetImmediate(float frontAlpha)
        {
            _motion.TryCancel();
            ApplyFrontAlpha(frontAlpha);
        }

        private void Fade(float startFront, float endFront, Action completed)
        {
            _motion.TryCancel();

            float from = Mathf.Clamp(startFront, 0f, _targetAlpha);
            float to = Mathf.Clamp(endFront, 0f, _targetAlpha);

            if (_duration <= 0f || !Application.isPlaying || Mathf.Approximately(from, to))
            {
                ApplyFrontAlpha(to);
                completed();
                return;
            }

            ApplyFrontAlpha(from);
            _motion = LMotion.Create(from, to, _duration)
                .WithEase(_ease)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(completed)
                .Bind(this, static (alpha, self) => self.ApplyFrontAlpha(alpha))
                .AddTo(gameObject);
        }

        private void ApplyFrontAlpha(float frontAlpha)
        {
            float front = Mathf.Clamp(frontAlpha, 0f, _targetAlpha);
            float remaining = 1f - front;
            float back = remaining > 0.0001f
                ? Mathf.Clamp01((_targetAlpha - front) / remaining)
                : 0f;

            _frontFade.alpha = front;
            _backFade.alpha = back;
        }
    }
}
