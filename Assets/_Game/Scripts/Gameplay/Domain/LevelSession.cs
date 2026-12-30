using System;
using System.Collections.Generic;

namespace BaggageRush.Gameplay
{
    /// <summary>
    /// Игровая сессия уровня без зависимости от Unity.
    /// Все перемещения предметов проходят через эту модель.
    /// </summary>
    public sealed class LevelSession
    {
        const int CartSlotCount = 3;

        readonly LevelDefinition _definition;
        readonly FlightCart[] _cartSlots = new FlightCart[CartSlotCount];
        readonly Queue<FlightDefinition> _upcomingFlights;
        readonly Queue<BaggageItem> _refeedQueue = new Queue<BaggageItem>();
        readonly List<BaggageItem> _conveyor = new List<BaggageItem>();

        int _nextBaggageIndex;
        int _completedFlights;
        int _comboCount;
        int _maxCombo;
        int _spawnOrder;
        float _spawnTimer;
        float _comboRemaining;
        float _freezeRemaining;
        string _draggedBaggageId;
        string _overflowBaggageId;
        bool _secondChanceUsed;
        bool _extraBufferCapacityApplied;

        public LevelDefinition Definition => _definition;
        public LevelStatus Status { get; private set; } = LevelStatus.Ready;
        public int CompletedFlights => _completedFlights;
        public int TargetCompletedFlights => _definition.TargetCompletedFlights;
        public int ComboCount => _comboCount;
        public int MaxCombo => _maxCombo;
        public float FreezeRemainingSeconds => _freezeRemaining;
        public bool SecondChanceUsed => _secondChanceUsed;
        public bool HasActiveDrag => !string.IsNullOrEmpty(_draggedBaggageId);
        public string ActiveDragBaggageId => _draggedBaggageId;
        public BaggageItem ActiveDragBaggage => HasActiveDrag ? FindBaggage(_draggedBaggageId) : null;
        public int RemainingBaggageCount => _definition.BaggageSequence.Count - _nextBaggageIndex + _refeedQueue.Count;
        public int RefeedQueueCount => _refeedQueue.Count;
        public BufferInventory Buffer { get; }
        public IReadOnlyList<BaggageItem> ConveyorBaggage => _conveyor.AsReadOnly();
        public IReadOnlyList<FlightCart> CartSlots => Array.AsReadOnly(_cartSlots);

        public event Action<BaggageItem> BaggageSpawned;
        public event Action<FlightCart> FlightStartedDeparting;
        public event Action<LevelStatus> StatusChanged;
        public event Action Changed;

        public LevelSession(LevelDefinition definition)
        {
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (!_definition.IsValid)
                throw new ArgumentException("Некорректная конфигурация уровня: "
                    + string.Join(" ", _definition.ValidationErrors), nameof(definition));

            Buffer = new BufferInventory(_definition.BufferCapacity);
            _upcomingFlights = new Queue<FlightDefinition>(_definition.UpcomingFlights);

            for (int i = 0; i < _definition.StartingFlights.Count; i++)
                _cartSlots[i] = new FlightCart(i, _definition.StartingFlights[i], _definition.CartCapacity);
        }

        public void Start()
        {
            if (Status != LevelStatus.Ready) return;
            SetStatus(LevelStatus.Playing);
            Changed?.Invoke();
        }

        public void Pause()
        {
            if (Status != LevelStatus.Playing) return;
            CancelDrag();
            SetStatus(LevelStatus.Paused);
        }

        public void Resume()
        {
            if (Status == LevelStatus.Paused)
                SetStatus(LevelStatus.Playing);
        }

        /// <summary>Продвигает симуляцию. Вызывать с unscaled delta time.</summary>
        public void Advance(float deltaSeconds)
        {
            if (Status != LevelStatus.Playing || deltaSeconds <= 0f) return;

            bool conveyorFrozen = _freezeRemaining > 0f;
            if (conveyorFrozen)
                _freezeRemaining = Math.Max(0f, _freezeRemaining - deltaSeconds);

            if (_comboRemaining > 0f)
            {
                _comboRemaining = Math.Max(0f, _comboRemaining - deltaSeconds);
                if (_comboRemaining <= 0f) _comboCount = 0;
            }

            AdvanceItemTimers(deltaSeconds);
            if (Status != LevelStatus.Playing) return;

            if (!conveyorFrozen)
            {
                AdvanceConveyor(deltaSeconds);
                if (Status != LevelStatus.Playing) return;
                AdvanceSpawning(deltaSeconds);
            }

            Changed?.Invoke();
        }

        public LevelActionResult TryBeginDrag(string baggageId)
        {
            if (Status != LevelStatus.Playing) return Result(LevelActionCode.LevelNotPlaying);
            if (HasActiveDrag) return Result(LevelActionCode.DragAlreadyActive);

            BaggageItem baggage = FindInConveyor(baggageId) ?? Buffer.Find(baggageId);
            if (baggage == null) return Result(LevelActionCode.BaggageNotFound);
            if (baggage.Kind == BaggageKind.Closed && !baggage.IsScanned)
                return Result(LevelActionCode.BaggageNotReady);
            if (baggage.Location == BaggageLocation.Conveyor && baggage.ConveyorProgress >= 1f)
                return Result(LevelActionCode.BaggageNotFound);

            baggage.IsDragging = true;
            _draggedBaggageId = baggage.Id;
            Changed?.Invoke();
            return Result(LevelActionCode.Success, baggage.Id);
        }

        public LevelActionResult TryDropOnCart(int cartSlotIndex)
        {
            if (Status != LevelStatus.Playing) return Result(LevelActionCode.LevelNotPlaying);
            if (!HasActiveDrag) return Result(LevelActionCode.DragNotActive);

            BaggageItem baggage = FindBaggage(_draggedBaggageId);
            FlightCart cart = GetCart(cartSlotIndex);

            if (baggage == null || cart == null || !cart.CanAccept(baggage))
            {
                LevelActionCode error = GetCartDropError(baggage, cart);
                CancelDrag();
                return Result(error);
            }

            bool fromBuffer = baggage.Location == BaggageLocation.Buffer;
            if (fromBuffer)
            {
                BaggageItem removed;
                if (!Buffer.TryRemove(baggage.Id, out removed))
                {
                    CancelDrag();
                    return Result(LevelActionCode.BaggageNotFound);
                }
            }
            else if (!_conveyor.Remove(baggage))
            {
                CancelDrag();
                return Result(LevelActionCode.BaggageNotFound);
            }

            _draggedBaggageId = null;
            baggage.IsDragging = false;
            if (!cart.TryAccept(baggage))
                throw new InvalidOperationException("Состояние тележки изменилось во время атомарной загрузки.");

            int coins = AwardSuccessfulDelivery(baggage);
            if (cart.IsFull)
                MarkCartDeparting(cart);

            Changed?.Invoke();
            return Result(LevelActionCode.Success, baggage.Id, _completedFlights, _comboCount, coins);
        }

        public LevelActionResult TryDropInBuffer()
        {
            if (Status != LevelStatus.Playing) return Result(LevelActionCode.LevelNotPlaying);
            if (!HasActiveDrag) return Result(LevelActionCode.DragNotActive);

            BaggageItem baggage = FindBaggage(_draggedBaggageId);
            if (baggage == null)
            {
                CancelDrag();
                return Result(LevelActionCode.BaggageNotFound);
            }
            if (baggage.Location == BaggageLocation.Buffer)
            {
                CancelDrag();
                return Result(LevelActionCode.CannotMoveBufferToBuffer);
            }
            if (!Buffer.TryAdd(baggage, _definition.FragileBufferLimitSeconds))
            {
                CancelDrag();
                return Result(LevelActionCode.BufferFull);
            }

            _conveyor.Remove(baggage);
            _draggedBaggageId = null;
            Changed?.Invoke();
            return Result(LevelActionCode.Success, baggage.Id);
        }

        public void CancelDrag()
        {
            if (!HasActiveDrag) return;
            BaggageItem baggage = FindBaggage(_draggedBaggageId);
            if (baggage != null) baggage.IsDragging = false;
            _draggedBaggageId = null;
            Changed?.Invoke();
        }

        public bool CanDropOnCart(string baggageId, int slot)
        {
            BaggageItem baggage = FindBaggage(baggageId);
            FlightCart cart = GetCart(slot);
            return Status == LevelStatus.Playing && baggage != null && cart != null && cart.CanAccept(baggage);
        }

        public bool CanDropInBuffer(string baggageId)
        {
            BaggageItem baggage = FindBaggage(baggageId);
            return Status == LevelStatus.Playing && baggage != null
                && baggage.Location != BaggageLocation.Buffer && Buffer.CanFit(baggage);
        }

        public LevelActionResult TryScanSuspicious(string baggageId)
        {
            if (Status != LevelStatus.Playing) return Result(LevelActionCode.LevelNotPlaying);
            BaggageItem baggage = FindBaggage(baggageId);
            if (baggage == null) return Result(LevelActionCode.BaggageNotFound);
            if (baggage.Kind != BaggageKind.Suspicious || baggage.IsInspected || !_definition.HasXRayStation)
                return Result(LevelActionCode.ActionNotApplicable);

            baggage.MarkInspected();
            Changed?.Invoke();
            return Result(LevelActionCode.Success, baggage.Id);
        }

        public LevelActionResult TryCorrectMislabelledTag(string baggageId)
        {
            if (Status != LevelStatus.Playing) return Result(LevelActionCode.LevelNotPlaying);
            BaggageItem baggage = FindBaggage(baggageId);
            if (baggage == null) return Result(LevelActionCode.BaggageNotFound);
            if (baggage.Kind != BaggageKind.Mislabelled || baggage.IsTagCorrected || !_definition.HasTagDesk)
                return Result(LevelActionCode.ActionNotApplicable);

            baggage.CorrectTag();
            Changed?.Invoke();
            return Result(LevelActionCode.Success, baggage.Id);
        }

        public LevelActionResult TryUseMagnet()
        {
            if (Status != LevelStatus.Playing) return Result(LevelActionCode.LevelNotPlaying);
            if (HasActiveDrag) return Result(LevelActionCode.DragAlreadyActive);

            var candidates = new List<BaggageItem>(_conveyor);
            candidates.AddRange(Buffer.Items);
            candidates.Sort((a, b) => a.SpawnOrder.CompareTo(b.SpawnOrder));

            int moved = 0;
            int coins = 0;
            for (int i = 0; i < candidates.Count && moved < 5; i++)
            {
                BaggageItem baggage = candidates[i];
                if (!baggage.IsReadyForFlight) continue;

                FlightCart target = null;
                for (int slot = 0; slot < _cartSlots.Length; slot++)
                {
                    if (_cartSlots[slot] != null && _cartSlots[slot].CanAccept(baggage))
                    {
                        target = _cartSlots[slot];
                        break;
                    }
                }
                if (target == null) continue;

                if (baggage.Location == BaggageLocation.Buffer)
                {
                    BaggageItem removed;
                    if (!Buffer.TryRemove(baggage.Id, out removed)) continue;
                }
                else if (!_conveyor.Remove(baggage))
                    continue;

                if (!target.TryAccept(baggage))
                    throw new InvalidOperationException("Магнит не смог выполнить предварительно проверенную загрузку.");

                moved++;
                coins += AwardSuccessfulDelivery(baggage);
                if (target.IsFull) MarkCartDeparting(target);
                if (Status != LevelStatus.Playing) break;
            }

            Changed?.Invoke();
            return moved == 0 ? Result(LevelActionCode.NothingToMagnetize)
                : Result(LevelActionCode.Success, null, _completedFlights, _comboCount, coins);
        }

        public LevelActionResult TryActivateFreeze()
        {
            if (Status != LevelStatus.Playing) return Result(LevelActionCode.LevelNotPlaying);
            _freezeRemaining = Math.Max(_freezeRemaining, _definition.ConveyorFreezeSeconds);
            Changed?.Invoke();
            return Result(LevelActionCode.Success);
        }

        public LevelActionResult TryActivateExtraBufferSlot()
        {
            if (Status != LevelStatus.Playing) return Result(LevelActionCode.LevelNotPlaying);
            if (_extraBufferCapacityApplied || !Buffer.AddExtraCapacity(1))
                return Result(LevelActionCode.ActionNotApplicable);
            _extraBufferCapacityApplied = true;
            Changed?.Invoke();
            return Result(LevelActionCode.Success);
        }

        public LevelActionResult TryMixCartPositions()
        {
            if (Status != LevelStatus.Playing) return Result(LevelActionCode.LevelNotPlaying);
            if (HasActiveDrag) return Result(LevelActionCode.DragAlreadyActive);
            for (int i = 0; i < _cartSlots.Length; i++)
                if (_cartSlots[i] != null && _cartSlots[i].Status == FlightCartStatus.Departing)
                    return Result(LevelActionCode.CartUnavailable);

            FlightCart first = _cartSlots[0];
            _cartSlots[0] = _cartSlots[2];
            _cartSlots[2] = _cartSlots[1];
            _cartSlots[1] = first;
            for (int i = 0; i < _cartSlots.Length; i++)
                if (_cartSlots[i] != null) _cartSlots[i].SlotIndex = i;

            Changed?.Invoke();
            return Result(LevelActionCode.Success);
        }

        /// <summary>Второй шанс сохраняет багаж из буфера и предмет, вызвавший переполнение.</summary>
        public LevelActionResult TryUseSecondChance()
        {
            if (Status != LevelStatus.Lost || _secondChanceUsed)
                return Result(LevelActionCode.SecondChanceUnavailable);

            var toRefeed = new List<BaggageItem>(Buffer.Items);
            BaggageItem overflow = string.IsNullOrEmpty(_overflowBaggageId) ? null : FindInConveyor(_overflowBaggageId);
            if (overflow != null && !toRefeed.Exists(item => item.Id == overflow.Id))
                toRefeed.Add(overflow);
            toRefeed.Sort((a, b) => a.SpawnOrder.CompareTo(b.SpawnOrder));

            Buffer.Clear();
            if (overflow != null) _conveyor.Remove(overflow);
            for (int i = 0; i < toRefeed.Count; i++)
            {
                toRefeed[i].QueueForRefeed();
                _refeedQueue.Enqueue(toRefeed[i]);
            }

            if (!_extraBufferCapacityApplied)
            {
                Buffer.AddExtraCapacity(1);
                _extraBufferCapacityApplied = true;
            }

            _secondChanceUsed = true;
            _overflowBaggageId = null;
            _comboCount = 0;
            _comboRemaining = 0f;
            SetStatus(LevelStatus.Playing);
            Changed?.Invoke();
            return Result(LevelActionCode.Success);
        }

        public bool CompleteDepartureAnimation(int cartSlotIndex)
        {
            if (Status != LevelStatus.Playing || cartSlotIndex < 0 || cartSlotIndex >= _cartSlots.Length)
                return false;
            FlightCart cart = _cartSlots[cartSlotIndex];
            if (cart == null || cart.Status != FlightCartStatus.Departing) return false;

            _cartSlots[cartSlotIndex] = _upcomingFlights.Count > 0
                ? new FlightCart(cartSlotIndex, _upcomingFlights.Dequeue(), _definition.CartCapacity)
                : null;
            Changed?.Invoke();
            return true;
        }

        public BaggageItem FindBaggage(string baggageId)
        {
            if (string.IsNullOrWhiteSpace(baggageId)) return null;
            BaggageItem baggage = FindInConveyor(baggageId);
            if (baggage != null) return baggage;
            baggage = Buffer.Find(baggageId);
            if (baggage != null) return baggage;

            foreach (FlightCart cart in _cartSlots)
            {
                if (cart == null) continue;
                for (int i = 0; i < cart.Baggage.Count; i++)
                    if (cart.Baggage[i].Id == baggageId) return cart.Baggage[i];
            }
            foreach (BaggageItem queued in _refeedQueue)
                if (queued.Id == baggageId) return queued;
            return null;
        }

        void AdvanceItemTimers(float seconds)
        {
            foreach (BaggageItem baggage in _conveyor)
                baggage.AdvanceAge(seconds);

            foreach (BaggageItem baggage in Buffer.Items)
            {
                baggage.AdvanceAge(seconds);
                baggage.AdvanceBufferTimer(seconds);
                if (baggage.IsFragileTimerExpired)
                {
                    SetStatus(LevelStatus.Lost);
                    return;
                }
            }

            foreach (FlightCart cart in _cartSlots)
                if (cart != null)
                    foreach (BaggageItem baggage in cart.Baggage)
                        baggage.AdvanceAge(seconds);

            foreach (BaggageItem baggage in _refeedQueue)
                baggage.AdvanceAge(seconds);
        }

        void AdvanceConveyor(float seconds)
        {
            var ended = new List<BaggageItem>();
            for (int i = 0; i < _conveyor.Count; i++)
            {
                BaggageItem baggage = _conveyor[i];
                if (baggage.AdvanceOnConveyor(seconds, _definition.ConveyorTravelTimeSeconds, _definition.ScannerPoint))
                    Changed?.Invoke();
                if (!baggage.IsDragging && baggage.ConveyorProgress >= 1f)
                    ended.Add(baggage);
            }

            for (int i = 0; i < ended.Count; i++)
            {
                BaggageItem baggage = ended[i];
                if (!Buffer.TryAdd(baggage, _definition.FragileBufferLimitSeconds))
                {
                    _overflowBaggageId = baggage.Id;
                    SetStatus(LevelStatus.Lost);
                    return;
                }
                _conveyor.Remove(baggage);
            }
        }

        void AdvanceSpawning(float seconds)
        {
            if (_conveyor.Count >= _definition.MaxBaggageOnConveyor) return;
            if (_refeedQueue.Count == 0 && _nextBaggageIndex >= _definition.BaggageSequence.Count) return;

            _spawnTimer += seconds;
            while (_spawnTimer >= _definition.SpawnIntervalSeconds
                && _conveyor.Count < _definition.MaxBaggageOnConveyor)
            {
                _spawnTimer -= _definition.SpawnIntervalSeconds;
                if (!SpawnNextBaggage()) break;
            }
        }

        bool SpawnNextBaggage()
        {
            BaggageItem baggage;
            if (_refeedQueue.Count > 0)
            {
                baggage = _refeedQueue.Dequeue();
                baggage.PutOnConveyor();
            }
            else
            {
                if (_nextBaggageIndex >= _definition.BaggageSequence.Count) return false;
                BaggageDefinition definition = _definition.BaggageSequence[_nextBaggageIndex++];
                baggage = new BaggageItem(definition, _spawnOrder++, _definition.VipWindowSeconds,
                    _definition.FragileBufferLimitSeconds);
            }
            _conveyor.Add(baggage);
            BaggageSpawned?.Invoke(baggage);
            return true;
        }

        LevelActionCode GetCartDropError(BaggageItem baggage, FlightCart cart)
        {
            if (baggage == null) return LevelActionCode.BaggageNotFound;
            if (!baggage.IsReadyForFlight) return LevelActionCode.BaggageNotReady;
            if (cart == null || cart.Status != FlightCartStatus.Loading || cart.IsFull)
                return LevelActionCode.CartUnavailable;
            if (baggage.AirportCode != cart.AirportCode) return LevelActionCode.WrongDestination;
            return LevelActionCode.CartUnavailable;
        }

        int AwardSuccessfulDelivery(BaggageItem baggage)
        {
            _comboCount = _comboRemaining > 0f ? _comboCount + 1 : 1;
            _maxCombo = Math.Max(_maxCombo, _comboCount);
            _comboRemaining = _definition.ComboWindowSeconds;

            int coins = _definition.BaseBaggageCoins;
            if (baggage.Kind == BaggageKind.Vip && baggage.IsVipBonusActive) coins *= 3;
            if (_comboCount > 1)
                coins += (_comboCount - 1) * _definition.ComboBonusCoinsPerExtraStack;
            return coins;
        }

        void MarkCartDeparting(FlightCart cart)
        {
            _completedFlights++;
            FlightStartedDeparting?.Invoke(cart);

            if (_completedFlights >= _definition.TargetCompletedFlights)
            {
                _draggedBaggageId = null;
                _conveyor.Clear();
                Buffer.Clear();
                _refeedQueue.Clear();
                SetStatus(LevelStatus.Won);
            }
        }

        void SetStatus(LevelStatus status)
        {
            if (Status == status) return;
            Status = status;
            StatusChanged?.Invoke(status);
            if (status == LevelStatus.Lost) CancelDrag();
        }

        FlightCart GetCart(int slot) =>
            slot < 0 || slot >= _cartSlots.Length ? null : _cartSlots[slot];

        BaggageItem FindInConveyor(string id) => _conveyor.Find(item => item.Id == id);

        LevelActionResult Result(LevelActionCode code, string baggageId = null,
            int completedFlights = 0, int comboCount = 0, int coins = 0)
        {
            return new LevelActionResult(code, baggageId, completedFlights, comboCount, coins);
        }
    }
}