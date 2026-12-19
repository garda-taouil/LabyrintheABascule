using System;
using Labyrinthe.Core;
using UnityEngine;

namespace Labyrinthe.Gameplay
{
    /// <summary>
    /// Replace la bille au DERNIER checkpoint franchi quand elle tombe.
    ///
    /// Le tableau « checkpoints » contient les positions de passage :
    /// index 0 = point de départ, puis les checkpoints dans l'ordre du parcours.
    /// Les Transform sont enfants du plateau : leur position suit donc l'inclinaison.
    /// </summary>
    [RequireComponent(typeof(BallController))]
    [DisallowMultipleComponent]
    public sealed class BallRespawn : MonoBehaviour
    {
        [Tooltip("Index 0 = départ, puis checkpoints 1, 2, 3… dans l'ordre du parcours.")]
        [SerializeField] private Transform[] checkpoints = Array.Empty<Transform>();

        [Tooltip("Plateau à remettre à plat lors d'une réapparition.")]
        [SerializeField] private BoardTilt board;

        [Tooltip("Hauteur de réapparition au-dessus du point (m).")]
        [SerializeField, Range(0.1f, 2f)] private float spawnHeight = 0.4f;

        [Tooltip("Délai minimal entre deux réapparitions (s), pour ignorer un double déclenchement.")]
        [SerializeField, Range(0f, 1f)] private float respawnCooldown = 0.3f;

        private BallController ball;
        private CheckpointProgress progress;
        private float lastRespawnTime = float.NegativeInfinity;

        /// <summary>Un checkpoint a été franchi (index ≥ 1).</summary>
        public event Action<int> CheckpointReached;

        /// <summary>La bille est tombée et a été replacée (paramètre = index de réapparition).</summary>
        public event Action<int> Respawned;

        public int LastCheckpointIndex => progress != null ? progress.LastReachedIndex : 0;
        /// <summary>Nombre de checkpoints, sans compter le départ.</summary>
        public int CheckpointCount => Mathf.Max(0, checkpoints.Length - 1);
        public Vector3 CurrentSpawnPosition => SpawnPositionFor(LastCheckpointIndex);

        private void Awake()
        {
            ball = GetComponent<BallController>();

            if (checkpoints == null || checkpoints.Length == 0)
            {
                Debug.LogError($"[BallRespawn] « {name} » : le tableau Checkpoints est vide (l'élément 0 doit être le départ).", this);
                checkpoints = new[] { transform };
            }

            for (int i = 0; i < checkpoints.Length; i++)
            {
                if (checkpoints[i] == null)
                    Debug.LogError($"[BallRespawn] « {name} » : Checkpoints[{i}] est vide.", this);
            }

            if (board == null)
                Debug.LogError($"[BallRespawn] « {name} » : le champ Board est vide.", this);

            progress = new CheckpointProgress(checkpoints.Length);
        }

        /// <summary>Appelé par Checkpoint. Renvoie true si la progression avance.</summary>
        public bool ReachCheckpoint(int index)
        {
            if (index < 1 || index >= checkpoints.Length)
            {
                Debug.LogError($"[BallRespawn] Index de checkpoint {index} invalide (1..{checkpoints.Length - 1}).", this);
                return false;
            }

            if (!progress.Reach(index))
                return false;

            CheckpointReached?.Invoke(index);
            return true;
        }

        /// <summary>Appelé par HoleTrigger : replace la bille au dernier checkpoint franchi.</summary>
        public void Respawn()
        {
            if (Time.time - lastRespawnTime < respawnCooldown)
                return;
            lastRespawnTime = Time.time;

            // 1. Plateau à plat, pour que la bille ne reparte pas aussitôt dans le même trou.
            if (board != null)
                board.ResetTilt();

            // 2. Bille au-dessus du dernier checkpoint, sans vitesse.
            int index = progress.LastReachedIndex;
            ball.TeleportTo(SpawnPositionFor(index));

            Respawned?.Invoke(index);
        }

        /// <summary>Recommence la progression au départ (sans compter de chute).</summary>
        public void ResetToStart()
        {
            progress.Reset();
            if (board != null)
                board.ResetTilt();
            ball.TeleportTo(SpawnPositionFor(0));
        }

        private Vector3 SpawnPositionFor(int index)
        {
            Transform point = checkpoints[Mathf.Clamp(index, 0, checkpoints.Length - 1)];
            if (point == null)
                return transform.position;
            Vector3 up = board != null ? board.transform.up : Vector3.up;
            return point.position + up * spawnHeight;
        }
    }
}
