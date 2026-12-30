using System.Collections.Generic;

namespace BaggageRush.Gameplay
{
    /// <summary>Учебный уровень из docs/GAMEPLAY_SPEC.md: AER, KZN, LED и затем IST.</summary>
    public static class LevelOneDefinition
    {
        public static LevelDefinition Create()
        {
            var airports = new List<AirportDefinition>
            {
                new AirportDefinition("AER", "Сочи", "#E66D62"),
                new AirportDefinition("KZN", "Казань", "#4285D4"),
                new AirportDefinition("LED", "Санкт-Петербург", "#36A477"),
                new AirportDefinition("IST", "Стамбул", "#E9B949"),
                new AirportDefinition("DXB", "Дубай", "#8B69C9")
            };

            var startingFlights = new List<FlightDefinition>
            {
                new FlightDefinition("F-AER-01", "AER"),
                new FlightDefinition("F-KZN-01", "KZN"),
                new FlightDefinition("F-LED-01", "LED")
            };

            var upcomingFlights = new List<FlightDefinition>
            {
                new FlightDefinition("F-IST-01", "IST")
            };

            string[] sequence =
            {
                "AER", "IST", "KZN", "LED",
                "AER", "KZN", "LED", "AER",
                "KZN", "LED", "AER", "IST",
                "KZN", "LED", "IST", "IST"
            };

            var baggage = new List<BaggageDefinition>();
            for (int i = 0; i < sequence.Length; i++)
                baggage.Add(new BaggageDefinition("L01-B" + (i + 1).ToString("00"), sequence[i]));

            return new LevelDefinition(
                id: "level-01",
                cityName: "Москва",
                targetCompletedFlights: 4,
                cartCapacity: 4,
                bufferCapacity: 6,
                maxBaggageOnConveyor: 5,
                spawnIntervalSeconds: 2.5f,
                conveyorTravelTimeSeconds: 14f,
                airports: airports,
                startingFlights: startingFlights,
                upcomingFlights: upcomingFlights,
                baggageSequence: baggage,
                scannerPoint: 0.18f,
                comboWindowSeconds: 3f,
                vipWindowSeconds: 5f,
                fragileBufferLimitSeconds: 10f,
                conveyorFreezeSeconds: 10f,
                baseBaggageCoins: 1,
                comboBonusCoinsPerExtraStack: 1);
        }
    }
}