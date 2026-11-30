#nullable enable

using CatCode.EventPrimitives;
using CatCode.StatefulEffects;
using UnityEngine;
using UnityEngine.UI;

namespace CatCode.Modals
{
    [RequireComponent(typeof(Canvas))]
    [RequireComponent(typeof(CanvasGroup))]
    [RequireComponent(typeof(GraphicRaycaster))]
    public sealed class ModalShell : MonoBehaviour, IModalShell
    {
        [SerializeField] private CanvasGroup _canvasGroup = null!;
        [SerializeField] private GraphicRaycaster _raycaster = null!;
        [SerializeField] private MonoShowHide _displayEffect = null!;
        [SerializeField] private MonoShowHide _focusEffect = null!;

        private readonly EventValue<bool> _isInteractable = new(false);

        public GameObject GameObject => gameObject;
        public Transform Transform => transform;
        public IShowHide DisplayEffect => _displayEffect;
        public IShowHide FocusEffect => _focusEffect;
        public IReadOnlyEventValue<bool> IsInteractable => _isInteractable;

        public void SetContext(in ModalShellContext context)
        {
            if (_displayEffect is IModalShellContextReceiver displayReceiver)
                displayReceiver.SetContext(context);
            if (_focusEffect is IModalShellContextReceiver focusReceiver)
                focusReceiver.SetContext(context);
        }

        public void SetInteractable(bool interactable)
        {
            _canvasGroup.interactable = interactable;
            _canvasGroup.blocksRaycasts = interactable;
            _raycaster.enabled = interactable;
            _isInteractable.Value = interactable;
        }

        public void ResetState()
        {
            if (this == null)
                return;

            SetInteractable(false);

            if (_displayEffect != null)
                _displayEffect.SetHidden();
            if (_focusEffect != null)
                _focusEffect.Stop();
        }

        private void Awake()
        {
            _isInteractable.Value = _canvasGroup.interactable &&
                _canvasGroup.blocksRaycasts &&
                _raycaster.enabled;
        }

#if UNITY_EDITOR
        private void Reset()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = false;

            _canvasGroup = GetComponent<CanvasGroup>();
            _raycaster = GetComponent<GraphicRaycaster>();
        }
#endif
    }
}
