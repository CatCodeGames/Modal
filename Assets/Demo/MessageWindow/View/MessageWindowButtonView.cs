#nullable enable

using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCode.Modals.MessageWindows
{
    public sealed class MessageWindowButtonView : MonoBehaviour
    {
        [SerializeField] private Button _button = null!;
        [SerializeField] private TMP_Text _label = null!;
        [SerializeField] private Image _background = null!;
        [SerializeField] private Color _defaultColor = new(0.24f, 0.29f, 0.38f, 1f);
        [SerializeField] private Color _primaryColor = new(0.23f, 0.51f, 0.96f, 1f);
        [SerializeField] private Color _destructiveColor = new(0.80f, 0.25f, 0.28f, 1f);

        private int _index;
        private Action<int>? _onClicked;

        internal void Render(int index, MessageWindowButton model, Action<int> onClicked)
        {
            _index = index;
            _onClicked = onClicked;
            _label.text = model.Label;

            if (_background != null)
                _background.color = ResolveColor(model.Style);
        }

        private void Awake() => _button.onClick.AddListener(HandleClick);

        private void OnDestroy()
        {
            if (_button != null)
                _button.onClick.RemoveListener(HandleClick);
        }

        private void HandleClick() => _onClicked?.Invoke(_index);

        private Color ResolveColor(MessageButtonStyle style) => style switch
        {
            MessageButtonStyle.Primary => _primaryColor,
            MessageButtonStyle.Destructive => _destructiveColor,
            _ => _defaultColor
        };
    }
}
