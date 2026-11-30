#nullable enable

using System.Collections.Generic;
using CatCode.Modals.BusyWindows;
using CatCode.Modals.MessageWindows;
using UnityEngine;

namespace CatCode.Modals.Demo
{
    public sealed class ModalDemoBootstrap : MonoBehaviour
    {
        [Header("Modal Infrastructure")]
        [SerializeField] private ModalStageView _stageView = null!;
        [SerializeField] private ModalContainerReference<MessageWindowContainer> _windowPrefabRef = null!;
        [SerializeField] private ModalContainerReference<MessageWindowContainer> _alertWindowPrefabRef = null!;
        [SerializeField] private ModalContainerReference<MessageWindowContainer> _celebrationWindowPrefabRef = null!;
        [SerializeField] private ModalContainerReference<BusyWindowContainer> _busyWindowPrefabRef = null!;
        [SerializeField] private Transform _inactiveRoot = null!;

        [Header("Scene Components")]
        [SerializeField] private DemoSceneSandbox _sceneSandbox = null!;
        [SerializeField] private ModalDemoBackInput _backInput = null!;
        [SerializeField] private ModalDemoControlPanel _controlPanel = null!;

        private ModalService? _modalService;

        private void Awake()
        {
            var loader = new AddressablesContainerLoader(_inactiveRoot);
            var factories = new ModalFactoryRegistry();
            factories.Register(MessageWindowFactory.Create(
                new Dictionary<MessageWindowStyle, ModalContainerReference<MessageWindowContainer>>
                {
                    [MessageWindowStyle.Default] = _windowPrefabRef,
                    [MessageWindowStyle.Alert] = _alertWindowPrefabRef,
                    [MessageWindowStyle.Celebration] = _celebrationWindowPrefabRef
                },
                loader));
            factories.Register(BusyWindowFactory.Create(_busyWindowPrefabRef, loader));

            var stage = new ModalStage(_stageView);
            _modalService = new ModalService(factories, stage);

            _controlPanel.Initialize(_modalService);
            _sceneSandbox.Initialize(_modalService, _controlPanel.Log);
            _backInput.Initialize(_modalService, _controlPanel.Log);
        }

        private void OnDestroy()
        {
            _modalService?.Dispose();
            _modalService = null;
        }
    }
}
