#nullable enable

using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CatCode.Modals.Demo
{
    public sealed class ModalDemoBackInput : MonoBehaviour
    {
        [SerializeField] private Button _backgroundButton = null!;

        private IModalService? _modalService;
        private Action<string>? _onLog;

        public void Initialize(IModalService modalService, Action<string>? onLog = null)
        {
            _modalService = modalService;
            _onLog = onLog;
        }

        private void OnEnable()
        {
            if (_backgroundButton != null)
                _backgroundButton.onClick.AddListener(OnBackgroundClicked);
        }

        private void OnDisable()
        {
            if (_backgroundButton != null)
                _backgroundButton.onClick.RemoveListener(OnBackgroundClicked);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                TryHandleBack("Esc");
        }

        private void OnBackgroundClicked() => TryHandleBack("OutsideClick");

        private void TryHandleBack(string source)
        {
            if (_modalService == null)
                return;

            var result = _modalService.TryHandleBack();
            _onLog?.Invoke($"TryHandleBack ({source}) -> {result}");
        }
    }
}
