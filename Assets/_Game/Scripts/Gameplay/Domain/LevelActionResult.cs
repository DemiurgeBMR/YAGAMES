namespace BaggageRush.Gameplay
{
    public enum LevelActionCode
    {
        Success = 0,
        LevelNotPlaying = 1,
        BaggageNotFound = 2,
        CartUnavailable = 3,
        WrongDestination = 4,
        BufferFull = 5,
        NoMoreBaggage = 6
    }

    /// <summary>
    /// Результат действия игрока или автоматического события уровня.
    /// </summary>
    public readonly struct LevelActionResult
    {
        public LevelActionCode Code { get; }
        public bool Succeeded => Code == LevelActionCode.Success;

        public LevelActionResult(LevelActionCode code)
        {
            Code = code;
        }
    }
}
