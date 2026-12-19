namespace Labyrinthe.Core
{
    /// <summary>Résultat d'un niveau terminé, transmis du GameManager à l'interface.</summary>
    public readonly struct LevelResult
    {
        public readonly int Level;
        public readonly float Time;
        public readonly float BestTime;
        public readonly bool IsNewRecord;
        public readonly bool HadPreviousRecord;
        public readonly int Falls;
        public readonly bool IsLastLevel;

        public LevelResult(int level, float time, float bestTime, bool isNewRecord, bool hadPreviousRecord, int falls, bool isLastLevel)
        {
            Level = level;
            Time = time;
            BestTime = bestTime;
            IsNewRecord = isNewRecord;
            HadPreviousRecord = hadPreviousRecord;
            Falls = falls;
            IsLastLevel = isLastLevel;
        }
    }

    /// <summary>États d'un niveau.</summary>
    public enum LevelState
    {
        Countdown,
        Playing,
        Completed
    }
}
