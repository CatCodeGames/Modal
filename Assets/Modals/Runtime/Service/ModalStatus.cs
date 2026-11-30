#nullable enable

using System;

namespace CatCode.Modals
{
    public readonly struct ModalStatus : IEquatable<ModalStatus>
    {
        public ModalLifecycleState Lifecycle { get; }
        public ModalCloseReason CloseReason { get; }

        public ModalStatus(ModalLifecycleState lifecycle, ModalCloseReason closeReason = ModalCloseReason.None)
        {
            Lifecycle = lifecycle;
            CloseReason = closeReason;
        }

        public bool Equals(ModalStatus other)
            => Lifecycle == other.Lifecycle && CloseReason == other.CloseReason;

        public override bool Equals(object? obj)
            => obj is ModalStatus other && Equals(other);

        public override int GetHashCode()
            => HashCode.Combine((int)Lifecycle, (int)CloseReason);

        public static bool operator ==(ModalStatus left, ModalStatus right) => left.Equals(right);

        public static bool operator !=(ModalStatus left, ModalStatus right) => !left.Equals(right);

        public override string ToString()
            => $"ModalStatus(Lifecycle={Lifecycle}, CloseReason={CloseReason})";
    }
}
