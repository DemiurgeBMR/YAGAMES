using System;
using System.Collections.Generic;

namespace BaggageRush.Gameplay
{
    /// <summary>Неизменяемые данные уровня, отделённые от состояния игровой сессии.</summary>
    public sealed class LevelDefinition
    {
        public string Id { get; }
        public string CityName { get; }
        public int TargetCompletedFlights { get; }
        public int CartCapacity { get; }
        public int BufferCapacity { get; }
        public int MaxBaggageOnConveyor { get; }
        public float SpawnIntervalSeconds { get; }
        public float ConveyorTravelTimeSeconds { get; }
        public float ScannerPoint { get; }
        public float ComboWindowSeconds { get; }
        public float VipWindowSeconds { get; }
        public float FragileBufferLimitSeconds { get; }
        public float ConveyorFreezeSeconds { get; }
        public int BaseBaggageCoins { get; }
        public int ComboBonusCoinsPerExtraStack { get; }
        public bool HasXRayStation { get; }
        public bool HasTagDesk { get; }
        public IReadOnlyList<AirportDefinition> Airports { get; }
        public IReadOnlyList<FlightDefinition> StartingFlights { get; }
        public IReadOnlyList<FlightDefinition> UpcomingFlights { get; }
        public IReadOnlyList<BaggageDefinition> BaggageSequence { get; }
        public IReadOnlyList<string> ValidationErrors { get; }
        public bool IsValid => ValidationErrors.Count == 0;

        public LevelDefinition(string id, string cityName, int targetCompletedFlights,
            int cartCapacity, int bufferCapacity, int maxBaggageOnConveyor,
            float spawnIntervalSeconds, float conveyorTravelTimeSeconds,
            IReadOnlyList<AirportDefinition> airports,
            IReadOnlyList<FlightDefinition> startingFlights,
            IReadOnlyList<FlightDefinition> upcomingFlights,
            IReadOnlyList<BaggageDefinition> baggageSequence,
            float scannerPoint = 0.18f, float comboWindowSeconds = 3f,
            float vipWindowSeconds = 5f, float fragileBufferLimitSeconds = 10f,
            float conveyorFreezeSeconds = 10f, int baseBaggageCoins = 1,
            int comboBonusCoinsPerExtraStack = 1, bool hasXRayStation = true, bool hasTagDesk = true)
        {
            Id = id ?? string.Empty;
            CityName = cityName ?? string.Empty;
            TargetCompletedFlights = targetCompletedFlights;
            CartCapacity = cartCapacity;
            BufferCapacity = bufferCapacity;
            MaxBaggageOnConveyor = maxBaggageOnConveyor;
            SpawnIntervalSeconds = spawnIntervalSeconds;
            ConveyorTravelTimeSeconds = conveyorTravelTimeSeconds;
            ScannerPoint = scannerPoint;
            ComboWindowSeconds = comboWindowSeconds;
            VipWindowSeconds = vipWindowSeconds;
            FragileBufferLimitSeconds = fragileBufferLimitSeconds;
            ConveyorFreezeSeconds = conveyorFreezeSeconds;
            BaseBaggageCoins = baseBaggageCoins;
            ComboBonusCoinsPerExtraStack = comboBonusCoinsPerExtraStack;
            HasXRayStation = hasXRayStation;
            HasTagDesk = hasTagDesk;

            Airports = Copy(airports);
            StartingFlights = Copy(startingFlights);
            UpcomingFlights = Copy(upcomingFlights);
            BaggageSequence = Copy(baggageSequence);
            ValidationErrors = Validate();
        }

        public AirportDefinition FindAirport(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;
            for (int i = 0; i < Airports.Count; i++)
                if (string.Equals(Airports[i].Code, code, StringComparison.OrdinalIgnoreCase))
                    return Airports[i];
            return null;
        }

        List<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Id)) errors.Add("Не указан ID уровня.");
            if (string.IsNullOrWhiteSpace(CityName)) errors.Add("Не указан город уровня.");
            if (TargetCompletedFlights <= 0) errors.Add("Цель отправленных рейсов должна быть больше нуля.");
            if (CartCapacity != 4) errors.Add("Вместимость тележки по спецификации должна быть 4.");
            if (BufferCapacity != 6) errors.Add("Базовая вместимость буфера должна быть 6 единиц.");
            if (MaxBaggageOnConveyor <= 0 || MaxBaggageOnConveyor > 5)
                errors.Add("Лимит чемоданов на ленте должен быть от 1 до 5.");
            if (SpawnIntervalSeconds <= 0f || ConveyorTravelTimeSeconds <= 0f)
                errors.Add("Время появления и движения должно быть больше нуля.");
            if (ScannerPoint <= 0f || ScannerPoint >= 1f)
                errors.Add("Точка сканера должна быть между 0 и 1.");
            if (ComboWindowSeconds <= 0f || VipWindowSeconds <= 0f || FragileBufferLimitSeconds <= 0f)
                errors.Add("Таймеры игровых механик должны быть больше нуля.");
            if (Airports.Count == 0) errors.Add("Не задан справочник аэропортов.");
            if (StartingFlights.Count == 0 || StartingFlights.Count > 3)
                errors.Add("В начале должно быть от одной до трёх тележек.");
            if (TargetCompletedFlights > StartingFlights.Count + UpcomingFlights.Count)
                errors.Add("Очередь рейсов короче цели уровня.");
            if (BaggageSequence.Count == 0) errors.Add("Очередь багажа пуста.");

            var airportCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (AirportDefinition airport in Airports)
            {
                if (airport == null) { errors.Add("Справочник содержит пустой аэропорт."); continue; }
                if (!airportCodes.Add(airport.Code)) errors.Add("Повторяется код аэропорта: " + airport.Code);
            }

            var flightIds = new HashSet<string>(StringComparer.Ordinal);
            var flightCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (FlightDefinition flight in EnumerateFlights())
            {
                if (flight == null) { errors.Add("Очередь содержит пустой рейс."); continue; }
                if (!flightIds.Add(flight.Id)) errors.Add("Повторяется ID рейса: " + flight.Id);
                if (!airportCodes.Contains(flight.AirportCode))
                    errors.Add("У рейса нет аэропорта в справочнике: " + flight.AirportCode);
                int count;
                flightCounts.TryGetValue(flight.AirportCode, out count);
                flightCounts[flight.AirportCode] = count + 1;
            }

            var baggageIds = new HashSet<string>(StringComparer.Ordinal);
            var baggageCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (BaggageDefinition baggage in BaggageSequence)
            {
                if (baggage == null) { errors.Add("Очередь содержит пустой чемодан."); continue; }
                if (!baggageIds.Add(baggage.Id)) errors.Add("Повторяется ID чемодана: " + baggage.Id);
                if (!airportCodes.Contains(baggage.AirportCode))
                    errors.Add("Для чемодана не найден аэропорт: " + baggage.AirportCode);
                int count;
                baggageCounts.TryGetValue(baggage.AirportCode, out count);
                baggageCounts[baggage.AirportCode] = count + 1;
                if (baggage.Kind == BaggageKind.Suspicious && !HasXRayStation)
                    errors.Add("Для подозрительного багажа нужна рентген-станция: " + baggage.Id);
                if (baggage.Kind == BaggageKind.Mislabelled && !HasTagDesk)
                    errors.Add("Для перепутанной бирки нужна стойка переоформления: " + baggage.Id);
                if (baggage.Kind == BaggageKind.Mislabelled && string.IsNullOrWhiteSpace(baggage.InitialTagCode))
                    errors.Add("У багажа с перепутанной биркой должен быть исходный код: " + baggage.Id);
            }

            foreach (KeyValuePair<string, int> flight in flightCounts)
            {
                int baggageCount;
                baggageCounts.TryGetValue(flight.Key, out baggageCount);
                int required = flight.Value * CartCapacity;
                if (baggageCount != required)
                    errors.Add("Для направления " + flight.Key + " нужно " + required
                        + " чемоданов, задано " + baggageCount + ".");
            }

            foreach (KeyValuePair<string, int> baggage in baggageCounts)
                if (!flightCounts.ContainsKey(baggage.Key))
                    errors.Add("Для багажа " + baggage.Key + " нет рейса в очереди.");

            foreach (BaggageDefinition baggage in BaggageSequence)
            {
                if (baggage == null || baggage.Kind != BaggageKind.PetCarrier) continue;
                bool hasPetFlight = false;
                foreach (FlightDefinition flight in EnumerateFlights())
                    if (flight != null && flight.AirportCode == baggage.AirportCode && flight.AllowsPets)
                        hasPetFlight = true;
                if (!hasPetFlight) errors.Add("Для переноски с питомцем нет подходящего рейса: " + baggage.Id);
            }
            return errors;
        }

        IEnumerable<FlightDefinition> EnumerateFlights()
        {
            for (int i = 0; i < StartingFlights.Count; i++) yield return StartingFlights[i];
            for (int i = 0; i < UpcomingFlights.Count; i++) yield return UpcomingFlights[i];
        }

        static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> source)
        {
            if (source == null) return Array.AsReadOnly(new T[0]);
            var copy = new T[source.Count];
            for (int i = 0; i < source.Count; i++) copy[i] = source[i];
            return Array.AsReadOnly(copy);
        }
    }
}