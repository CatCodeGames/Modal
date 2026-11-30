#nullable enable

using System;
using CatCode.StatefulEffects;
using LitMotion;
using UnityEngine;

namespace CatCode.Modals.Demo
{
    public sealed class FocusScaleShowHide : CallbackShowHide
    {
        [SerializeField] private RectTransform _panel = null!;
        [SerializeField, Min(0f)] private float _focusSeconds = 0.25f;
        [SerializeField, Range(0.5f, 1f)] private float _unfocusedScale = 0.9f;
        [SerializeField] private Ease _ease = Ease.OutCubic;

        private Vector3 _focusedScale;
        private MotionHandle _motion;

        protected override void OnInitialize() => _focusedScale = _panel.localScale;

        protected override void OnShow(ShowHideState from, Action completed) => Scale(_focusedScale, completed);
        protected override void OnHide(ShowHideState from, Action completed) => Scale(_focusedScale * _unfocusedScale, completed);

        protected override void OnSetShown(ShowHideState from)
        {
            _motion.TryCancel();
            _panel.localScale = _focusedScale;
        }

        protected override void OnSetHidden(ShowHideState from)
        {
            _motion.TryCancel();
            _panel.localScale = _focusedScale * _unfocusedScale;
        }

        protected override void OnStop(ShowHideState from) => _motion.TryCancel();

        private void Scale(Vector3 end, Action completed)
        {
            _motion.TryCancel();
            var start = _panel.localScale;
            if (_focusSeconds <= 0f || !Application.isPlaying || start == end)
            {
                _panel.localScale = end;
                completed();
                return;
            }

            _motion = LMotion.Create(start, end, _focusSeconds)
                .WithEase(_ease)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(completed)
                .Bind(_panel, static (scale, panel) => panel.localScale = scale)
                .AddTo(gameObject);
        }
    }
}
