using System;

namespace Labyrinthe.Core
{
    /// <summary>
    /// Stockage clé/valeur des meilleurs temps. L'interface permet d'utiliser PlayerPrefs dans le jeu
    /// et un stockage en mémoire dans les tests (pour ne pas effacer les vrais records).
    /// </summary>
    public interface IBestTimeStorage
    {
        bool TryLoad(string key, out float value);
        void Save(string key, float value);
        void Delete(string key);
    }

    /// <summary>
    /// Règles des meilleurs temps, en C# simple :
    /// - une clé par niveau ;
    /// - un temps ne remplace le record que s'il est strictement plus court ;
    /// - un temps invalide (négatif, nul, infini, NaN) est refusé.
    /// </summary>
    public sealed class BestTimeBook
    {
        public const string DefaultKeyPrefix = "Labyrinthe.BestTime.Level";

        private readonly IBestTimeStorage storage;
        private readonly string keyPrefix;

        public BestTimeBook(IBestTimeStorage storage, string keyPrefix = DefaultKeyPrefix)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
            this.keyPrefix = string.IsNullOrEmpty(keyPrefix) ? DefaultKeyPrefix : keyPrefix;
        }

        /// <summary>Clé PlayerPrefs du niveau (ex. « Labyrinthe.BestTime.Level1 »).</summary>
        public string KeyFor(int level)
        {
            if (level < 1)
                throw new ArgumentOutOfRangeException(nameof(level), "Le numéro de niveau commence à 1.");
            return keyPrefix + level;
        }

        public static bool IsValidTime(float seconds)
        {
            return seconds > 0f && !float.IsNaN(seconds) && !float.IsInfinity(seconds);
        }

        /// <summary>Renvoie true et le record si le niveau en possède un.</summary>
        public bool TryGetBest(int level, out float best)
        {
            if (storage.TryLoad(KeyFor(level), out best) && IsValidTime(best))
                return true;
            best = 0f;
            return false;
        }

        /// <summary>Vrai si ce temps battrait le record actuel (ou s'il n'y a pas encore de record).</summary>
        public bool WouldBeRecord(int level, float seconds)
        {
            if (!IsValidTime(seconds))
                return false;
            return !TryGetBest(level, out float best) || seconds < best;
        }

        /// <summary>
        /// Propose un temps. Renvoie true s'il devient le nouveau record (et l'enregistre),
        /// false sinon (le record existant est conservé).
        /// </summary>
        public bool Submit(int level, float seconds)
        {
            if (!WouldBeRecord(level, seconds))
                return false;
            storage.Save(KeyFor(level), seconds);
            return true;
        }

        public void Clear(int level)
        {
            storage.Delete(KeyFor(level));
        }

        public void ClearAll(int levelCount)
        {
            for (int level = 1; level <= levelCount; level++)
                Clear(level);
        }
    }
}
