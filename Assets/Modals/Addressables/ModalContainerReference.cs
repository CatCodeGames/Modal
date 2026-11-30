#nullable enable

using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Object = UnityEngine.Object;

namespace CatCode.Modals
{
    [Serializable]
    public class ModalContainerReference<TContainer> : AssetReferenceGameObject
        where TContainer : class, IModalContainer
    {
        public ModalContainerReference(string guid) : base(guid)
        {
        }

        public override bool ValidateAsset(Object obj)
            => obj is GameObject go && go.TryGetComponent<TContainer>(out _);

        public override bool ValidateAsset(string path)
        {
#if UNITY_EDITOR
            if (!base.ValidateAsset(path))
                return false;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return prefab != null && prefab.TryGetComponent<TContainer>(out _);
#else
            return false;
#endif
        }
    }
}
