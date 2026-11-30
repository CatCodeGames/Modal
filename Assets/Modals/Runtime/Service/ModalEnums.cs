#nullable enable

namespace CatCode.Modals
{
    public enum ModalLifecycleState
    {
        None,
        Queued,
        Loading,
        Showing,
        Open,
        Closing,
        Closed
    }

    public enum ModalCloseReason
    {
        None,
        Self,
        Handle,
        QueueCleared,
        Force,
        Failed
    }

    public enum ModalShowMode
    {
        Enqueue,
        Push
    }

    public enum ModalBackResult
    {
        NotHandled,
        Handled,
        Blocked
    }
}
