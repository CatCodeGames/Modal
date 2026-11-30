#nullable enable

using System;
using CatCode.EventPrimitives;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCode.Modals.Demo
{
    public sealed class DemoSceneSandbox : MonoBehaviour
    {
        [SerializeField] private GraphicRaycaster _raycaster = null!;
        [SerializeField] private TMP_Text _raycasterBadge = null!;
        [SerializeField] private Button _clickButton = null!;
        [SerializeField] private TMP_Text _clickLabel = null!;

        private IDisposable? _activeSubscription;
        private Action<string>? _onLog;
        private int _clicks;

        public void Initialize(IModalService modalService, Action<string>? onLog = null)
        {
            _onLog = onLog;
            _activeSubscription?.Dispose();
            _activeSubscription = modalService.IsActive.AddListenerScoped(OnServiceActiveChanged);

            OnServiceActiveChanged(modalService.IsActive.Value);
            RefreshClickLabel();
        }

        private void OnEnable()
        {
            if (_clickButton != null)
                _clickButton.onClick.AddListener(OnClickButtonClicked);
        }

        private void OnDisable()
        {
            if (_clickButton != null)
                _clickButton.onClick.RemoveListener(OnClickButtonClicked);
        }

        private void OnDestroy()
        {
            _activeSubscription?.Dispose();
            _activeSubscription = null;
        }

        private void OnServiceActiveChanged(bool isActive)
        {
            if (_raycaster != null)
                _raycaster.enabled = !isActive;

            if (_raycasterBadge != null)
            {
                _raycasterBadge.text = isActive
                    ? "Scene Raycaster: BLOCKED"
                    : "Scene Raycaster: ACTIVE";
                _raycasterBadge.color = isActive
                    ? new Color(0.98f, 0.55f, 0.35f, 1f)
                    : new Color(0.25f, 0.85f, 0.55f, 1f);
            }
        }

        private void OnClickButtonClicked()
        {
            _clicks++;
            RefreshClickLabel();
            _onLog?.Invoke($"Scene click #{_clicks}");
        }

        private void RefreshClickLabel()
        {
            if (_clickLabel != null)
                _clickLabel.text = $"Scene Clicks: {_clicks}";
        }
    }
}
