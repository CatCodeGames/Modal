#nullable enable

namespace CatCode.Modals.BusyWindows
{
    public readonly struct BusyWindowRequest : IModalRequest
    {
        public BusyWindowModel Model { get; }

        public BusyWindowRequest(BusyWindowModel model)
        {
            Model = model;
        }
    }
}
