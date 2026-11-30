#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace CatCode.Modals
{
    public sealed class AddressablesContainerLoader
    {
        private readonly Transform _inactiveRoot;

        public AddressablesContainerLoader(Transform inactiveRoot) => _inactiveRoot = inactiveRoot;

        public async UniTask<(TContainer Container, Action Release)> LoadAsync<TContainer>(
            ModalContainerReference<TContainer> prefabRef,
            CancellationToken ct)
            where TContainer : class, IModalContainer
        {
            ct.ThrowIfCancellationRequested();

            var handle = Addressables.InstantiateAsync(prefabRef, _inactiveRoot, trackHandle: false);
            try
            {
                var instance = await handle.ToUniTask(cancellationToken: ct);
                if (!instance.TryGetComponent<TContainer>(out var container))
                    throw new InvalidOperationException($"Prefab '{instance.name}' is missing '{typeof(TContainer).Name}' on its root.");

                bool released = false;
                return (container, Release);

                void Release()
                {
                    if (released)
                        return;

                    released = true;
                    if (handle.IsValid())
                        Addressables.ReleaseInstance(handle);
                }
            }
            catch
            {
                ReleaseHandle(handle);
                throw;
            }
        }

        private static void ReleaseHandle(AsyncOperationHandle<GameObject> handle)
        {
            if (!handle.IsValid())
                return;

            if (handle.IsDone)
            {
                ReleaseCompletedHandle(handle);
                return;
            }

            handle.Completed += static completedHandle => ReleaseCompletedHandle(completedHandle);
        }

        private static void ReleaseCompletedHandle(AsyncOperationHandle<GameObject> handle)
        {
            if (!handle.IsValid())
                return;

            if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null)
                Addressables.ReleaseInstance(handle);
            else
                Addressables.Release(handle);
        }
    }
}
