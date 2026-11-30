#nullable enable

using System.Collections.Generic;
using CatCode.EventPrimitives;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCode.Modals.MessageWindows
{
    public sealed class MessageWindowView : MonoBehaviour, IMessageWindowView
    {
        [SerializeField] private TMP_Text _title = null!;
        [SerializeField] private TMP_Text _message = null!;
        [SerializeField] private Button _closeButton = null!;
        [SerializeField] private Transform _buttonsRoot = null!;
        [SerializeField] private MessageWindowButtonView _buttonTemplate = null!;

        private readonly List<MessageWindowButtonView> _buttons = new();
        private readonly EventSource<int> _buttonClicked = new();
        private readonly EventSource _closeClicked = new();

        public IReadOnlyEventSource<int> ButtonClicked => _buttonClicked;
        public IReadOnlyEventSource CloseClicked => _closeClicked;

        public void Render(MessageWindowModel model)
        {
            _title.text = model.Title;
            _message.text = model.Message;
            _closeButton.gameObject.SetActive(model.ShowCloseButton);
            _buttonTemplate.gameObject.SetActive(false);

            while (_buttons.Count < model.Buttons.Count)
                _buttons.Add(Instantiate(_buttonTemplate, _buttonsRoot));

            for (int i = 0; i < _buttons.Count; i++)
            {
                bool visible = i < model.Buttons.Count;
                var buttonView = _buttons[i];
                if (visible)
                    buttonView.Render(i, model.Buttons[i], OnButtonClicked);
                buttonView.gameObject.SetActive(visible);
            }
        }

        private void Awake()
        {
            _closeButton.onClick.AddListener(OnCloseClicked);
            _buttonTemplate.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_closeButton != null)
                _closeButton.onClick.RemoveListener(OnCloseClicked);
        }

        private void OnButtonClicked(int index) => _buttonClicked.Raise(index);
        private void OnCloseClicked() => _closeClicked.Raise();
    }
}
