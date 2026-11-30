#nullable enable

using System;
using CatCode.StatefulEffects;
using UnityEngine;

namespace CatCode.Modals
{
    [Serializable]
    public sealed class ModalStageLayout
    {
        [SerializeField] private RectTransform _viewport = null!;
        [SerializeField] private RectTransform _passiveRoot = null!;
        [SerializeField] private RectTransform _transitionRoot = null!;
        [SerializeField] private RectTransform _activeRoot = null!;
        [SerializeField] private MonoShowHide _backgroundFade = null!;
        [SerializeField] private MonoShowHide _layerCrossfade = null!;

        public RectTransform Viewport => _viewport != null ? _viewport : _activeRoot;
        public RectTransform PassiveRoot => _passiveRoot;
        public RectTransform TransitionRoot => _transitionRoot;
        public RectTransform ActiveRoot => _activeRoot;
        public IShowHide BackgroundFadeEffect => _backgroundFade;
        public IShowHide LayerCrossfadeEffect => _layerCrossfade;
    }
}
