#nullable enable

using System;
using CatCode.StatefulEffects;
using LitMotion;
using UnityEngine;

namespace CatCode.Modals
{
    public sealed class CanvasGroupFadeShowHide : CallbackShowHide
    {
        [SerializeField] private CanvasGroup _canvasGroup = null!;
        [SerializeField, Min(0f)] private float _duration = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _shownAlpha = 1f;
        [SerializeField] private bool _controlRaycasts = true;
        [SerializeField] private Ease _ease = Ease.Linear;

        private MotionHandle _motion;

        protected override void OnShow(ShowHideState from, Action completed)
        {
            SetRaycasts(true);
            float start = from is ShowHideState.Hidden or ShowHideState.None ? 0f : _canvasGroup.alpha;
            Fade(start, _shownAlpha, disableRaycastsOnComplete: false, completed);
        }

        protected override void OnHide(ShowHideState from, Action completed)
        {
            float start = from is ShowHideState.Shown or ShowHideState.None ? _shownAlpha : _canvasGroup.alpha;
            Fade(start, 0f, disableRaycastsOnComplete: true, completed);
        }

        protected override void OnSetShown(ShowHideState from)
        {
            _motion.TryCancel();
            _canvasGroup.alpha = _shownAlpha;
            SetRaycasts(true);
        }

        protected override void OnSetHidden(ShowHideState from)
        {
            _motion.TryCancel();
            _canvasGroup.alpha = 0f;
            SetRaycasts(false);
        }

        protected override void OnStop(ShowHideState from) => _motion.TryCancel();

        private void Fade(float startAlpha, float endAlpha, bool disableRaycastsOnComplete, Action completed)
        {
            _motion.TryCancel();

            float from = Mathf.Clamp(startAlpha, 0f, _shownAlpha);
            float to = Mathf.Clamp(endAlpha, 0f, _shownAlpha);

            if (_duration <= 0f || !Application.isPlaying || Mathf.Approximately(from, to))
            {
                _canvasGroup.alpha = to;
                if (disableRaycastsOnComplete)
                    SetRaycasts(false);
                completed();
                return;
            }

            _canvasGroup.alpha = from;
            Action onComplete = disableRaycastsOnComplete
                ? () =>
                {
                    SetRaycasts(false);
                    completed();
                }
                : completed;

            _motion = LMotion.Create(from, to, _duration)
                .WithEase(_ease)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(onComplete)
                .Bind(_canvasGroup, static (alpha, group) => group.alpha = alpha)
                .AddTo(gameObject);
        }

        private void SetRaycasts(bool enabled)
        {
            if (!_controlRaycasts)
                return;

            _canvasGroup.blocksRaycasts = enabled;
            _canvasGroup.interactable = enabled;
        }
    }
}
