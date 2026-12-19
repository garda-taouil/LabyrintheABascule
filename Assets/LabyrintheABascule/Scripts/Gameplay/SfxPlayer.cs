using UnityEngine;

namespace Labyrinthe.Gameplay
{
    /// <summary>
    /// Joue les effets sonores du niveau en écoutant les événements des autres systèmes.
    /// Aucun autre script ne l'appelle : il suffit de le retirer pour couper le son.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class SfxPlayer : MonoBehaviour
    {
        [Header("Sources d'événements")]
        [SerializeField] private LevelManager level;
        [SerializeField] private BallRespawn respawn;
        [SerializeField] private GoalTrigger goal;

        [Header("Sons")]
        [SerializeField] private AudioClip countdownBeep;
        [SerializeField] private AudioClip goBeep;
        [SerializeField] private AudioClip checkpoint;
        [SerializeField] private AudioClip fall;
        [SerializeField] private AudioClip victory;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            if (level == null || respawn == null || goal == null)
                Debug.LogError($"[SfxPlayer] « {name} » : un champ de la section « Sources d'événements » est vide.", this);
        }

        private void OnEnable()
        {
            if (level != null) level.CountdownTick += OnCountdownTick;
            if (respawn != null)
            {
                respawn.CheckpointReached += OnCheckpointReached;
                respawn.Respawned += OnRespawned;
            }
            if (goal != null) goal.GoalReached += OnGoalReached;
        }

        private void OnDisable()
        {
            if (level != null) level.CountdownTick -= OnCountdownTick;
            if (respawn != null)
            {
                respawn.CheckpointReached -= OnCheckpointReached;
                respawn.Respawned -= OnRespawned;
            }
            if (goal != null) goal.GoalReached -= OnGoalReached;
        }

        private void OnCountdownTick(int secondsLeft) => Play(secondsLeft > 0 ? countdownBeep : goBeep);
        private void OnCheckpointReached(int index) => Play(checkpoint);
        private void OnRespawned(int index) => Play(fall);
        private void OnGoalReached() => Play(victory);

        private void Play(AudioClip clip)
        {
            if (clip != null)
                source.PlayOneShot(clip);
        }
    }
}
