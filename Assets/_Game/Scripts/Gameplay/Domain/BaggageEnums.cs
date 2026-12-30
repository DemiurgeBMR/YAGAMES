using System;
namespace BaggageRush.Gameplay
{
    public enum BaggageKind { Standard = 0, Closed = 1, Heavy = 2, Vip = 3, Fragile = 4, PetCarrier = 5, Suspicious = 6, Mislabelled = 7 }
    public enum BaggageLocation { Conveyor = 0, Buffer = 1, RefeedQueue = 2, Cart = 3 }
    public enum LevelStatus { Ready = 0, Playing = 1, Paused = 2, Won = 3, Lost = 4 }
    public enum FlightCartStatus { Loading = 0, Departing = 1 }
}