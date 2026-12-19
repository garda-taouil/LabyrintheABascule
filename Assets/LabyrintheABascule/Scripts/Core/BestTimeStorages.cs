using System.Collections.Generic;
using UnityEngine;

namespace Labyrinthe.Core
{
    /// <summary>
    /// Stockage réel des records : PlayerPrefs (registre sous Windows, fichier plist sous macOS).
    /// Les valeurs survivent à la fermeture et au redémarrage du jeu.
    /// </summary>
    public sealed class PlayerPrefsBestTimeStorage : IBestTimeStorage
    {
        public bool TryLoad(string key, out float value)
        {
            if (PlayerPrefs.HasKey(key))
            {
                value = PlayerPrefs.GetFloat(key);
                return true;
            }
            value = 0f;
            return false;
        }

        public void Save(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            // Écrit tout de suite sur le disque : un plantage ou un arrêt brutal ne fait pas perdre le record.
            PlayerPrefs.Save();
        }

        public void Delete(string key)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Stockage en mémoire, utilisé par les tests automatiques.</summary>
    public sealed class MemoryBestTimeStorage : IBestTimeStorage
    {
        private readonly Dictionary<string, float> values = new Dictionary<string, float>();

        public int Count => values.Count;

        public bool TryLoad(string key, out float value) => values.TryGetValue(key, out value);

        public void Save(string key, float value) => values[key] = value;

        public void Delete(string key) => values.Remove(key);
    }
}
