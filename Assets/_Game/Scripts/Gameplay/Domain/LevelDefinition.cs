using System;
using System.Collections.Generic;

namespace BaggageRush.Gameplay
{
    /// <summary>
    /// Конфигурация уровня, не меняющаяся во время прохождения.
    /// </summary>
    public sealed class LevelDefinition
    {
        public int CartCapacity { get; }
        public int BufferCapacity { get; }
        public int TargetCompletedFlights { get; }
        public IReadOnlyList<BaggageColor> StartingCartColors { get; }
        public IReadOnlyList<BaggageColor> UpcomingCartColors { get; }
        public IReadOnlyList<BaggageColor> BaggageSequence { get; }

        public LevelDefinition(
            int cartCapacity,
            int bufferCapacity,
            int targetCompletedFlights,
            IReadOnlyList<BaggageColor> startingCartColors,
            IReadOnlyList<BaggageColor> upcomingCartColors,
            IReadOnlyList<BaggageColor> baggageSequence)
        {
            if (cartCapacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(cartCapacity));
            if (bufferCapacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(bufferCapacity));
            if (targetCompletedFlights <= 0)
                throw new ArgumentOutOfRangeException(nameof(targetCompletedFlights));
            if (startingCartColors == null || startingCartColors.Count == 0 || startingCartColors.Count > 3)
                throw new ArgumentException("Нужно указать от одного до трёх стартовых рейсов.", nameof(startingCartColors));
            if (upcomingCartColors == null)
                throw new ArgumentNullException(nameof(upcomingCartColors));
            if (baggageSequence == null)
                throw new ArgumentNullException(nameof(baggageSequence));

            CartCapacity = cartCapacity;
            BufferCapacity = bufferCapacity;
            TargetCompletedFlights = targetCompletedFlights;
            StartingCartColors = new List<BaggageColor>(startingCartColors).AsReadOnly();
            UpcomingCartColors = new List<BaggageColor>(upcomingCartColors).AsReadOnly();
            BaggageSequence = new List<BaggageColor>(baggageSequence).AsReadOnly();
        }
    }
}
