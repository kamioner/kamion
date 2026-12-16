using System;

namespace Game.Gameplay
{
    /// <summary>Zero-based coordinates of a restored receipt. Both are null without a selection.</summary>
    public readonly struct ReceiptPage
    {
        public int? PageIndex { get; }
        public int? Position { get; }

        ReceiptPage(int pageIndex, int position)
        {
            PageIndex = pageIndex;
            Position = position;
        }

        public static ReceiptPage FromIndex(int restoredIndex, int capacity)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (restoredIndex < 0) return default;
            return new ReceiptPage(restoredIndex / capacity, restoredIndex % capacity);
        }
    }
}
