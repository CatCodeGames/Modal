#nullable enable

using UnityEngine;

namespace CatCode.Modals
{
    public sealed class ModalStageView : MonoBehaviour
    {
        [SerializeField] private ModalStageLayout _layout = new();

        public ModalStageLayout Layout => _layout;
    }
}
