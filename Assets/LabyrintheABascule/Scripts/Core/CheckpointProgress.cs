using System;

namespace Labyrinthe.Core
{
    /// <summary>
    /// Mémorise le dernier point de passage franchi, en C# simple.
    /// Index 0 = point de départ ; 1, 2, 3… = checkpoints dans l'ordre du parcours.
    /// Repasser sur un checkpoint plus ancien ne fait pas reculer la progression :
    /// la bille revient toujours au checkpoint le plus avancé déjà franchi.
    /// </summary>
    public sealed class CheckpointProgress
    {
        public int Count { get; }
        public int LastReachedIndex { get; private set; }

        /// <param name="count">Nombre de positions, départ compris (au moins 1).</param>
        public CheckpointProgress(int count)
        {
            if (count < 1)
                throw new ArgumentOutOfRangeException(nameof(count), "Il faut au moins le point de départ.");
            Count = count;
        }

        /// <summary>Renvoie true si ce checkpoint fait avancer la progression.</summary>
        public bool Reach(int index)
        {
            if (index < 0 || index >= Count)
                throw new ArgumentOutOfRangeException(nameof(index), $"Index {index} hors de [0 ; {Count - 1}].");
            if (index <= LastReachedIndex)
                return false;
            LastReachedIndex = index;
            return true;
        }

        public void Reset()
        {
            LastReachedIndex = 0;
        }
    }
}
