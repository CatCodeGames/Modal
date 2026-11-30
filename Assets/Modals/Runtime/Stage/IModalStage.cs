#nullable enable

using Cysharp.Threading.Tasks;

namespace CatCode.Modals
{
    public interface IModalStage
    {
        StageLayer GetLayer(IModalShell shell);
        UniTask ShowAsync(IModalShell shell);
        UniTask HideAsync(IModalShell shell);
        void Clear();
    }
}
