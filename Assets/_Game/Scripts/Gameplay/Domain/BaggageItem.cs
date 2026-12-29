using System;

namespace BaggageRush.Gameplay
{
    /// <summary>
    /// Данные одного обычного чемодана. Положение на ленте хранится отдельно.
    /// </summary>
    public sealed class BaggageItem
    {
        public string Id { get; }
        public BaggageColor Color { get; }

        public BaggageItem(string id, BaggageColor color)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("У чемодана должен быть непустой идентификатор.", nameof(id));

            Id = id;
            Color = color;
        }
    }
}
