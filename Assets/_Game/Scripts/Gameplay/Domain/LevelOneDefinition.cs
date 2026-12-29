using System.Collections.Generic;

namespace BaggageRush.Gameplay
{
    /// <summary>
    /// Стартовая конфигурация обучающего уровня.
    /// </summary>
    public static class LevelOneDefinition
    {
        public static LevelDefinition Create()
        {
            return new LevelDefinition(
                cartCapacity: 2,
                bufferCapacity: 6,
                targetCompletedFlights: 3,
                startingCartColors: new[]
                {
                    BaggageColor.Red,
                    BaggageColor.Blue,
                    BaggageColor.Green
                },
                upcomingCartColors: new[]
                {
                    BaggageColor.Yellow
                },
                baggageSequence: new[]
                {
                    BaggageColor.Red,
                    BaggageColor.Yellow,
                    BaggageColor.Blue,
                    BaggageColor.Red,
                    BaggageColor.Yellow,
                    BaggageColor.Blue,
                    BaggageColor.Yellow,
                    BaggageColor.Blue
                });
        }
    }
}
