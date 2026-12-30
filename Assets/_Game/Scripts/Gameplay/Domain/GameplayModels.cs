using System;
using System.Collections.Generic;

namespace BaggageRush.Gameplay
{
    public sealed class AirportDefinition
    {
        public string Code { get; }
        public string CityName { get; }
        public string ColorHex { get; }

        public AirportDefinition(string code, string cityName, string colorHex)
        {
            if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Код аэропорта обязателен.", nameof(code));
            if (string.IsNullOrWhiteSpace(cityName)) throw new ArgumentException("Название города обязательно.", nameof(cityName));
            Code = code.Trim().ToUpperInvariant();
            CityName = cityName.Trim();
            ColorHex = string.IsNullOrWhiteSpace(colorHex) ? "#61718A" : colorHex.Trim();
        }
    }

    public sealed class FlightDefinition
    {
        public string Id { get; }
        public string AirportCode { get; }
        public bool AllowsPets { get; }

        public FlightDefinition(string id, string airportCode, bool allowsPets = false)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("У рейса должен быть ID.", nameof(id));
            if (string.IsNullOrWhiteSpace(airportCode)) throw new ArgumentException("У рейса должен быть код аэропорта.", nameof(airportCode));
            Id = id.Trim();
            AirportCode = airportCode.Trim().ToUpperInvariant();
            AllowsPets = allowsPets;
        }
    }

    public sealed class BaggageDefinition
    {
        public string Id { get; }
        public string AirportCode { get; }
        public BaggageKind Kind { get; }
        public string InitialTagCode { get; }

        public BaggageDefinition(string id, string airportCode, BaggageKind kind = BaggageKind.Standard, string initialTagCode = null)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("У чемодана должен быть ID.", nameof(id));
            if (string.IsNullOrWhiteSpace(airportCode)) throw new ArgumentException("У чемодана должен быть код назначения.", nameof(airportCode));
            Id = id.Trim();
            AirportCode = airportCode.Trim().ToUpperInvariant();
            Kind = kind;
            InitialTagCode = string.IsNullOrWhiteSpace(initialTagCode) ? string.Empty : initialTagCode.Trim().ToUpperInvariant();
        }
    }

    public sealed class BaggageItem
    {
        readonly string _initialTagCode;
        readonly float _vipWindowSeconds;
        public string Id { get; }
        public string AirportCode { get; }
        public BaggageKind Kind { get; }
        public int SpawnOrder { get; }
        public BaggageLocation Location { get; internal set; }
        public float ConveyorProgress { get; private set; }
        public float AgeSeconds { get; private set; }
        public float FragileBufferSecondsRemaining { get; private set; }
        public bool IsDragging { get; internal set; }
        public bool IsScanned { get; private set; }
        public bool IsInspected { get; private set; }
        public bool IsTagCorrected { get; private set; }
        public bool IsVipBonusActive { get; private set; }
        public int BufferUnits => Kind == BaggageKind.Heavy ? 2 : 1;

        public string VisibleAirportCode
        {
            get
            {
                if (Kind == BaggageKind.Closed && !IsScanned) return "?";
                if (Kind == BaggageKind.Suspicious && !IsInspected) return "SCAN";
                if (Kind == BaggageKind.Mislabelled && !IsTagCorrected)
                    return string.IsNullOrEmpty(_initialTagCode) ? "???" : _initialTagCode;
                return AirportCode;
            }
        }

        public bool IsReadyForFlight =>
            !(Kind == BaggageKind.Closed && !IsScanned)
            && !(Kind == BaggageKind.Suspicious && !IsInspected)
            && !(Kind == BaggageKind.Mislabelled && !IsTagCorrected);

        public bool IsFragileTimerExpired =>
            Kind == BaggageKind.Fragile && Location == BaggageLocation.Buffer && FragileBufferSecondsRemaining <= 0f;

        public BaggageItem(BaggageDefinition definition, int spawnOrder, float vipWindowSeconds, float fragileLimitSeconds)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            Id = definition.Id;
            AirportCode = definition.AirportCode;
            Kind = definition.Kind;
            SpawnOrder = spawnOrder;
            _initialTagCode = definition.InitialTagCode;
            _vipWindowSeconds = Math.Max(0f, vipWindowSeconds);
            Location = BaggageLocation.Conveyor;
            FragileBufferSecondsRemaining = Math.Max(0f, fragileLimitSeconds);
            IsVipBonusActive = Kind == BaggageKind.Vip && _vipWindowSeconds > 0f;
            IsScanned = Kind != BaggageKind.Closed;
            IsInspected = Kind != BaggageKind.Suspicious;
            IsTagCorrected = Kind != BaggageKind.Mislabelled;
        }

        internal void AdvanceAge(float seconds)
        {
            if (seconds <= 0f) return;
            AgeSeconds += seconds;
            if (Kind == BaggageKind.Vip && AgeSeconds > _vipWindowSeconds) IsVipBonusActive = false;
        }

        internal bool AdvanceOnConveyor(float seconds, float travelTime, float scanPoint)
        {
            if (seconds <= 0f || IsDragging || Location != BaggageLocation.Conveyor) return false;
            float previous = ConveyorProgress;
            ConveyorProgress = Math.Min(1f, ConveyorProgress + seconds / travelTime);
            if (Kind == BaggageKind.Closed && !IsScanned && previous < scanPoint && ConveyorProgress >= scanPoint)
            {
                IsScanned = true;
                return true;
            }
            return false;
        }

        internal void StoreInBuffer(float fragileLimit)
        {
            Location = BaggageLocation.Buffer;
            IsDragging = false;
            if (Kind == BaggageKind.Fragile) FragileBufferSecondsRemaining = fragileLimit;
        }

        internal void AdvanceBufferTimer(float seconds)
        {
            if (Kind == BaggageKind.Fragile && Location == BaggageLocation.Buffer)
                FragileBufferSecondsRemaining = Math.Max(0f, FragileBufferSecondsRemaining - seconds);
        }

        internal void QueueForRefeed()
        {
            Location = BaggageLocation.RefeedQueue;
            IsDragging = false;
            ConveyorProgress = 0f;
        }

        internal void PutOnConveyor()
        {
            Location = BaggageLocation.Conveyor;
            IsDragging = false;
            ConveyorProgress = 0f;
        }

        internal void PutInCart()
        {
            Location = BaggageLocation.Cart;
            IsDragging = false;
        }

        internal void MarkInspected() => IsInspected = true;
        internal void CorrectTag() => IsTagCorrected = true;
    }

    public sealed class FlightCart
    {
        readonly List<BaggageItem> _baggage = new List<BaggageItem>();
        public int SlotIndex { get; internal set; }
        public FlightDefinition Flight { get; }
        public string AirportCode => Flight.AirportCode;
        public int Capacity { get; }
        public int BaggageCount => _baggage.Count;
        public bool IsFull => BaggageCount >= Capacity;
        public FlightCartStatus Status { get; private set; }
        public IReadOnlyList<BaggageItem> Baggage => _baggage.AsReadOnly();

        public FlightCart(int slotIndex, FlightDefinition flight, int capacity)
        {
            if (slotIndex < 0) throw new ArgumentOutOfRangeException(nameof(slotIndex));
            if (flight == null) throw new ArgumentNullException(nameof(flight));
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            SlotIndex = slotIndex;
            Flight = flight;
            Capacity = capacity;
            Status = FlightCartStatus.Loading;
        }

        public bool CanAccept(BaggageItem baggage)
        {
            if (baggage == null || Status != FlightCartStatus.Loading || IsFull) return false;
            if (!baggage.IsReadyForFlight || baggage.AirportCode != AirportCode) return false;
            return baggage.Kind != BaggageKind.PetCarrier || Flight.AllowsPets;
        }

        internal bool TryAccept(BaggageItem baggage)
        {
            if (!CanAccept(baggage)) return false;
            _baggage.Add(baggage);
            baggage.PutInCart();
            if (IsFull) Status = FlightCartStatus.Departing;
            return true;
        }
    }

    public sealed class BufferInventory
    {
        readonly List<BaggageItem> _items = new List<BaggageItem>();
        public int BaseCapacity { get; }
        public int ExtraCapacity { get; private set; }
        public int Capacity => BaseCapacity + ExtraCapacity;
        public int UsedUnits
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _items.Count; i++) total += _items[i].BufferUnits;
                return total;
            }
        }
        public int FreeUnits => Capacity - UsedUnits;
        public IReadOnlyList<BaggageItem> Items => _items.AsReadOnly();

        public BufferInventory(int capacity)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            BaseCapacity = capacity;
        }

        public bool CanFit(BaggageItem baggage)
        {
            return baggage != null
                && baggage.Location != BaggageLocation.Buffer
                && !_items.Exists(item => item.Id == baggage.Id)
                && baggage.BufferUnits <= FreeUnits;
        }

        internal bool TryAdd(BaggageItem baggage, float fragileLimit)
        {
            if (!CanFit(baggage)) return false;
            baggage.StoreInBuffer(fragileLimit);
            _items.Add(baggage);
            return true;
        }

        internal bool TryRemove(string id, out BaggageItem baggage)
        {
            int index = _items.FindIndex(item => item.Id == id);
            if (index < 0) { baggage = null; return false; }
            baggage = _items[index];
            _items.RemoveAt(index);
            return true;
        }

        public BaggageItem Find(string id) => _items.Find(item => item.Id == id);
        internal void Clear() => _items.Clear();
        internal bool AddExtraCapacity(int units)
        {
            if (units <= 0 || ExtraCapacity + units > 1) return false;
            ExtraCapacity += units;
            return true;
        }
    }
}