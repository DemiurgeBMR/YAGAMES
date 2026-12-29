namespace BaggageRush.Gameplay
{
    /// <summary>
    /// Рейс в одном из трёх слотов. Принимает чемоданы только своего цвета.
    /// </summary>
    public sealed class FlightCart
    {
        public int SlotIndex { get; }
        public BaggageColor Color { get; }
        public int Capacity { get; }
        public int BaggageCount { get; private set; }
        public bool IsFull => BaggageCount >= Capacity;

        public FlightCart(int slotIndex, BaggageColor color, int capacity)
        {
            if (slotIndex < 0)
                throw new System.ArgumentOutOfRangeException(nameof(slotIndex));
            if (capacity <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(capacity));

            SlotIndex = slotIndex;
            Color = color;
            Capacity = capacity;
            BaggageCount = 0;
        }

        public bool TryAccept(BaggageItem baggage)
        {
            if (baggage == null || baggage.Color != Color || IsFull)
                return false;

            BaggageCount++;
            return true;
        }
    }
}
