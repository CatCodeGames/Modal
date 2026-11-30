#nullable enable

namespace CatCode.Modals
{
    /// <summary>
    /// <para>Opt-in contract for shell effects that need stage context (such as Viewport bounds).</para>
    /// <para>Опциональный контракт для эффектов оболочки, которым нужен контекст сцены (например, границы Viewport).</para>
    /// </summary>
    public interface IModalShellContextReceiver
    {
        void SetContext(in ModalShellContext context);
    }
}
