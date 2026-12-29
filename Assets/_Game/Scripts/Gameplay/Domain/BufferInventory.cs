using System;
using System.Collections.Generic;

namespace BaggageRush.Gameplay
{
    /// <summary>
    /// Временное хранилище чемоданов, для которых пока нет подходящего рейса.
    /// </summary>
    public sealed class BufferInventory
    {
        private readonly List<BaggageItem> _items = new List<BaggageItem>();

        public int Capacity { get; }
        public int Count => _items.Count;
        public int FreeSlots => Capacity - Count;
        public IReadOnlyList<BaggageItem> Items => _items.AsReadOnly();

        public BufferInventory(int capacity)
        {
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity));

            Capacity = capacity;
        }

        public bool TryAdd(BaggageItem baggage)
        {
            if (baggage == null || Count >= Capacity)
                return false;

            if (Contains(baggage.Id))
                return false;

            _items.Add(baggage);
            return true;
        }

        public bool TryRemove(string baggageId, out BaggageItem baggage)
        {
            int index = _items.FindIndex(item => item.Id == baggageId);
            if (index < 0)
            {
                baggage = null;
                return false;
            }

            baggage = _items[index];
            _items.RemoveAt(index);
            return true;
        }

        public bool Contains(string baggageId)
        {
            return _items.Exists(item => item.Id == baggageId);
        }
    }
}
