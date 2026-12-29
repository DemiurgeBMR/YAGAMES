using System;
using System.Collections.Generic;

namespace BaggageRush.Gameplay
{
    public enum LevelStatus
    {
        Ready = 0,
        Playing = 1,
        Won = 2,
        Lost = 3
    }

    /// <summary>
    /// Чистая игровая логика уровня. Не зависит от Unity, анимаций и SDK площадок.
    /// </summary>
    public sealed class LevelSession
    {
        private readonly LevelDefinition _definition;
        private readonly FlightCart[] _cartSlots;
        private readonly Queue<BaggageColor> _upcomingCarts;
        private readonly List<BaggageItem> _conveyorBaggage = new List<BaggageItem>();
        private int _nextBaggageIndex;
        private int _completedFlights;

        public LevelStatus Status { get; private set; } = LevelStatus.Ready;
        public int CompletedFlights => _completedFlights;
        public int TargetCompletedFlights => _definition.TargetCompletedFlights;
        public int SpawnedBaggageCount => _nextBaggageIndex;
        public int RemainingBaggageCount => _definition.BaggageSequence.Count - _nextBaggageIndex;
        public BufferInventory Buffer { get; }
        public IReadOnlyList<BaggageItem> ConveyorBaggage => _conveyorBaggage.AsReadOnly();
        public IReadOnlyList<FlightCart> CartSlots => Array.AsReadOnly(_cartSlots);

        public LevelSession(LevelDefinition definition)
        {
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
            _cartSlots = new FlightCart[3];
            _upcomingCarts = new Queue<BaggageColor>(_definition.UpcomingCartColors);
            Buffer = new BufferInventory(_definition.BufferCapacity);

            for (int i = 0; i < _definition.StartingCartColors.Count; i++)
                _cartSlots[i] = new FlightCart(i, _definition.StartingCartColors[i], _definition.CartCapacity);
        }

        public void Start()
        {
            if (Status == LevelStatus.Ready)
                Status = LevelStatus.Playing;
        }

        /// <summary>
        /// Создаёт следующий чемодан по сценарию. Интервал и движение задаёт Unity-представление.
        /// </summary>
        public LevelActionResult TrySpawnNextBaggage(out BaggageItem baggage)
        {
            baggage = null;
            if (Status != LevelStatus.Playing)
                return new LevelActionResult(LevelActionCode.LevelNotPlaying);

            if (_nextBaggageIndex >= _definition.BaggageSequence.Count)
                return new LevelActionResult(LevelActionCode.NoMoreBaggage);

            string id = "L01-B" + (_nextBaggageIndex + 1).ToString("00");
            baggage = new BaggageItem(id, _definition.BaggageSequence[_nextBaggageIndex]);
            _nextBaggageIndex++;
            _conveyorBaggage.Add(baggage);
            return new LevelActionResult(LevelActionCode.Success);
        }

        public LevelActionResult TrySendFromConveyor(string baggageId, int cartSlotIndex)
        {
            if (Status != LevelStatus.Playing)
                return new LevelActionResult(LevelActionCode.LevelNotPlaying);

            int baggageIndex = _conveyorBaggage.FindIndex(item => item.Id == baggageId);
            if (baggageIndex < 0)
                return new LevelActionResult(LevelActionCode.BaggageNotFound);

            FlightCart cart = GetCart(cartSlotIndex);
            if (cart == null)
                return new LevelActionResult(LevelActionCode.CartUnavailable);
            if (cart.Color != _conveyorBaggage[baggageIndex].Color)
                return new LevelActionResult(LevelActionCode.WrongDestination);

            BaggageItem baggage = _conveyorBaggage[baggageIndex];
            if (!cart.TryAccept(baggage))
                return new LevelActionResult(LevelActionCode.CartUnavailable);

            _conveyorBaggage.RemoveAt(baggageIndex);
            HandleCartIfFull(cart);
            return new LevelActionResult(LevelActionCode.Success);
        }

        public LevelActionResult TryStoreInBuffer(string baggageId)
        {
            if (Status != LevelStatus.Playing)
                return new LevelActionResult(LevelActionCode.LevelNotPlaying);

            int baggageIndex = _conveyorBaggage.FindIndex(item => item.Id == baggageId);
            if (baggageIndex < 0)
                return new LevelActionResult(LevelActionCode.BaggageNotFound);

            BaggageItem baggage = _conveyorBaggage[baggageIndex];
            if (!Buffer.TryAdd(baggage))
            {
                Status = LevelStatus.Lost;
                return new LevelActionResult(LevelActionCode.BufferFull);
            }

            _conveyorBaggage.RemoveAt(baggageIndex);
            return new LevelActionResult(LevelActionCode.Success);
        }

        /// <summary>
        /// Вызывается представлением, когда чемодан доезжает до конца ленты.
        /// </summary>
        public LevelActionResult TryMoveToBufferAtConveyorEnd(string baggageId)
        {
            return TryStoreInBuffer(baggageId);
        }

        public LevelActionResult TrySendFromBuffer(string baggageId, int cartSlotIndex)
        {
            if (Status != LevelStatus.Playing)
                return new LevelActionResult(LevelActionCode.LevelNotPlaying);

            if (!Buffer.Contains(baggageId))
                return new LevelActionResult(LevelActionCode.BaggageNotFound);

            FlightCart cart = GetCart(cartSlotIndex);
            if (cart == null)
                return new LevelActionResult(LevelActionCode.CartUnavailable);

            BaggageItem baggage = FindInBuffer(baggageId);
            if (cart.Color != baggage.Color)
                return new LevelActionResult(LevelActionCode.WrongDestination);
            if (!cart.TryAccept(baggage))
                return new LevelActionResult(LevelActionCode.CartUnavailable);

            BaggageItem removed;
            Buffer.TryRemove(baggageId, out removed);
            HandleCartIfFull(cart);
            return new LevelActionResult(LevelActionCode.Success);
        }

        private FlightCart GetCart(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _cartSlots.Length)
                return null;

            return _cartSlots[slotIndex];
        }

        private BaggageItem FindInBuffer(string baggageId)
        {
            for (int i = 0; i < Buffer.Items.Count; i++)
            {
                if (Buffer.Items[i].Id == baggageId)
                    return Buffer.Items[i];
            }

            return null;
        }

        private void HandleCartIfFull(FlightCart cart)
        {
            if (!cart.IsFull)
                return;

            _completedFlights++;

            if (_completedFlights >= _definition.TargetCompletedFlights)
            {
                Status = LevelStatus.Won;
                return;
            }

            if (_upcomingCarts.Count > 0)
            {
                BaggageColor nextColor = _upcomingCarts.Dequeue();
                _cartSlots[cart.SlotIndex] = new FlightCart(
                    cart.SlotIndex,
                    nextColor,
                    _definition.CartCapacity);
            }
            else
            {
                _cartSlots[cart.SlotIndex] = null;
            }
        }
    }
}
