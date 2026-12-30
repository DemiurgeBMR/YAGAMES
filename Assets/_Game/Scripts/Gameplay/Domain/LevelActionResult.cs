namespace BaggageRush.Gameplay
{
    public enum LevelActionCode
    {
        Success = 0, LevelNotPlaying = 1, BaggageNotFound = 2,
        DragAlreadyActive = 3, DragNotActive = 4, BaggageNotReady = 5,
        WrongDestination = 6, CartUnavailable = 7, BufferFull = 8,
        CannotMoveBufferToBuffer = 9, ActionNotApplicable = 10,
        SecondChanceUnavailable = 11, NoMoreBaggage = 12, NothingToMagnetize = 13
    }

    public readonly struct LevelActionResult
    {
        public LevelActionCode Code { get; }
        public string BaggageId { get; }
        public int CompletedFlights { get; }
        public int ComboCount { get; }
        public int CoinsAwarded { get; }
        public bool Succeeded => Code == LevelActionCode.Success;

        public LevelActionResult(LevelActionCode code, string baggageId = null,
            int completedFlights = 0, int comboCount = 0, int coinsAwarded = 0)
        {
            Code = code;
            BaggageId = baggageId;
            CompletedFlights = completedFlights;
            ComboCount = comboCount;
            CoinsAwarded = coinsAwarded;
        }
    }
}