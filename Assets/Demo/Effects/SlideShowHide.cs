#nullable enable

using System;
using CatCode.StatefulEffects;
using LitMotion;
using UnityEngine;

namespace CatCode.Modals.Demo
{
    public sealed class SlideShowHide : CallbackShowHide, IModalShellContextReceiver
    {
        private enum Edge { Left, Right, Top, Bottom }

        [SerializeField] private RectTransform _panel = null!;
        [SerializeField] private Edge _showFrom = Edge.Bottom;
        [SerializeField] private Edge _hideTo = Edge.Bottom;
        [SerializeField, Min(0f)] private float _slideSeconds = 0.35f;
        [SerializeField, Min(0f)] private float _edgePadding = 20f;
        [SerializeField] private Ease _ease = Ease.OutCubic;

        private readonly Vector3[] _viewportCorners = new Vector3[4];

        private RectTransform? _viewport;
        private Vector2 _shownPosition;
        private MotionHandle _motion;

        public void SetContext(in ModalShellContext context) => _viewport = context.Viewport;

        protected override void OnInitialize() => _shownPosition = _panel.anchoredPosition;

        protected override void OnShow(ShowHideState from, Action completed)
        {
            var start = from is ShowHideState.Hidden or ShowHideState.None
                ? GetOutsidePosition(_showFrom)
                : _panel.anchoredPosition;
            Move(start, _shownPosition, completed);
        }

        protected override void OnHide(ShowHideState from, Action completed)
            => Move(_panel.anchoredPosition, GetOutsidePosition(_hideTo), completed);

        protected override void OnSetShown(ShowHideState from)
        {
            _motion.TryCancel();
            _panel.anchoredPosition = _shownPosition;
        }

        protected override void OnSetHidden(ShowHideState from)
        {
            _motion.TryCancel();
            _panel.anchoredPosition = GetOutsidePosition(_hideTo);
        }

        protected override void OnStop(ShowHideState from) => _motion.TryCancel();

        private void Move(Vector2 start, Vector2 end, Action completed)
        {
            _motion.TryCancel();
            if (_slideSeconds <= 0f || !Application.isPlaying || start == end)
            {
                _panel.anchoredPosition = end;
                completed();
                return;
            }

            _panel.anchoredPosition = start;
            _motion = LMotion.Create(start, end, _slideSeconds)
                .WithEase(_ease)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(completed)
                .Bind(_panel, static (position, panel) => panel.anchoredPosition = position)
                .AddTo(gameObject);
        }

        private Vector2 GetOutsidePosition(Edge edge)
        {
            if (_panel.parent is not RectTransform parentRect)
                return _shownPosition;

            var bounds = GetViewportBoundsInParentSpace(parentRect);
            var rect = _panel.rect;
            var scale = _panel.localScale;
            var shownLocalPos = (Vector2)_panel.localPosition + (_shownPosition - _panel.anchoredPosition);
            var offset = edge switch
            {
                Edge.Left => new Vector2(bounds.xMin - _edgePadding - shownLocalPos.x - rect.xMax * scale.x, 0f),
                Edge.Right => new Vector2(bounds.xMax + _edgePadding - shownLocalPos.x - rect.xMin * scale.x, 0f),
                Edge.Top => new Vector2(0f, bounds.yMax + _edgePadding - shownLocalPos.y - rect.yMin * scale.y),
                _ => new Vector2(0f, bounds.yMin - _edgePadding - shownLocalPos.y - rect.yMax * scale.y)
            };
            return _shownPosition + offset;
        }

        private Rect GetViewportBoundsInParentSpace(RectTransform parentRect)
        {
            var viewport = _viewport != null ? _viewport : parentRect;
            if (viewport == parentRect)
                return parentRect.rect;

            viewport.GetWorldCorners(_viewportCorners);
            float xMin = float.PositiveInfinity;
            float yMin = float.PositiveInfinity;
            float xMax = float.NegativeInfinity;
            float yMax = float.NegativeInfinity;

            for (int i = 0; i < 4; i++)
            {
                var local = parentRect.InverseTransformPoint(_viewportCorners[i]);
                if (local.x < xMin) xMin = local.x;
                if (local.y < yMin) yMin = local.y;
                if (local.x > xMax) xMax = local.x;
                if (local.y > yMax) yMax = local.y;
            }

            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }
    }
}
