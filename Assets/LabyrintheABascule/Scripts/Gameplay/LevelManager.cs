using System;
using System.Collections;
using Labyrinthe.Core;
using Labyrinthe.Managers;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Labyrinthe.Gameplay
{
    /// <summary>
    /// Chef d'orchestre d'UN niveau (un par scène) :
    /// compte à rebours → partie → arrivée. Il compte les chutes, arrête le chronomètre
    /// et transmet le résultat au GameManager. Il ne connaît pas l'interface :
    /// l'interface écoute ses événements.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelManager : MonoBehaviour
    {
        [Header("Niveau")]
        [SerializeField, Min(1)] private int levelNumber = 1;
        [SerializeField] private string levelTitle = "Niveau";

        [Header("Références de la scène")]
        [SerializeField] private BoardTilt board;
        [SerializeField] private BallController ball;
        [SerializeField] private BallRespawn respawn;
        [SerializeField] private GameTimer timer;
        [SerializeField] private GoalTrigger goal;

        [Header("Entrées")]
        [Tooltip("Action « Gameplay/Restart » (touche R, bouton Select de la manette).")]
        [SerializeField] private InputActionReference restartAction;

        [Header("Déroulement")]
        [Tooltip("Durée du compte à rebours « 3, 2, 1 » avant le départ (s).")]
        [SerializeField, Range(0f, 5f)] private float countdownSeconds = 3f;

        public LevelState State { get; private set; } = LevelState.Countdown;
        public int Falls { get; private set; }
        public int LevelNumber => levelNumber;
        public string LevelTitle => levelTitle;
        public GameTimer Timer => timer;
        public BallRespawn Respawn => respawn;
        public BoardTilt Board => board;
        public BallController Ball => ball;
        public bool CanPause => State != LevelState.Completed;

        public event Action<LevelState> StateChanged;
        public event Action<int> FallsChanged;
        /// <summary>3, 2, 1 puis 0 (= « Partez ! »).</summary>
        public event Action<int> CountdownTick;
        public event Action<LevelResult> LevelCompleted;

        private void Awake()
        {
            Require(board, nameof(board));
            Require(ball, nameof(ball));
            Require(respawn, nameof(respawn));
            Require(timer, nameof(timer));
            Require(goal, nameof(goal));
            Require(restartAction, nameof(restartAction));

            // On compare avec l'index de CETTE scène : GameManager.CurrentLevel n'est mis à jour
            // qu'après l'Awake des objets de la nouvelle scène (événement sceneLoaded).
            GameManager gm = GameManager.Instance;
            int sceneLevel = gm != null ? gm.LevelNumberFromBuildIndex(gameObject.scene.buildIndex) : 0;
            if (sceneLevel != 0 && sceneLevel != levelNumber)
                Debug.LogWarning($"[LevelManager] Level Number = {levelNumber} mais la scène est le niveau {sceneLevel} dans Build Profiles.", this);
        }

        private void OnEnable()
        {
            if (goal != null) goal.GoalReached += OnGoalReached;
            if (respawn != null) respawn.Respawned += OnBallRespawned;
            if (restartAction != null && restartAction.action != null)
            {
                restartAction.action.Enable();
                restartAction.action.performed += OnRestartPerformed;
            }
        }

        private void OnDisable()
        {
            if (goal != null) goal.GoalReached -= OnGoalReached;
            if (respawn != null) respawn.Respawned -= OnBallRespawned;
            if (restartAction != null && restartAction.action != null)
            {
                restartAction.action.performed -= OnRestartPerformed;
                restartAction.action.Disable();
            }
        }

        private void Start()
        {
            StartCoroutine(CountdownRoutine());
        }

        private IEnumerator CountdownRoutine()
        {
            SetState(LevelState.Countdown);
            board.SetInputEnabled(false);
            ball.Freeze();
            timer.ResetTimer();

            int steps = Mathf.CeilToInt(countdownSeconds);
            for (int i = steps; i >= 1; i--)
            {
                CountdownTick?.Invoke(i);
                // WaitForSeconds utilise le temps du jeu : la pause suspend aussi le compte à rebours.
                yield return new WaitForSeconds(countdownSeconds / steps);
            }

            CountdownTick?.Invoke(0);
            board.SetInputEnabled(true);
            ball.Release();
            timer.StartTimer();
            SetState(LevelState.Playing);
        }

        private void OnGoalReached()
        {
            if (State != LevelState.Playing)
                return;

            timer.StopTimer();
            board.SetInputEnabled(false);
            ball.Freeze();
            SetState(LevelState.Completed);

            LevelResult result;
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                result = gm.CompleteLevel(levelNumber, timer.Elapsed, Falls);
            }
            else
            {
                Debug.LogWarning("[LevelManager] Aucun GameManager : le temps n'est pas enregistré.", this);
                result = new LevelResult(levelNumber, timer.Elapsed, timer.Elapsed, false, false, Falls, false);
            }

            LevelCompleted?.Invoke(result);
        }

        private void OnBallRespawned(int checkpointIndex)
        {
            Falls++;
            FallsChanged?.Invoke(Falls);
        }

        private void OnRestartPerformed(InputAction.CallbackContext context)
        {
            RestartLevel();
        }

        /// <summary>Recharge le niveau en cours (bouton Recommencer, touche R).</summary>
        public void RestartLevel()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.ReloadCurrentLevel();
            else
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void SetState(LevelState newState)
        {
            State = newState;
            StateChanged?.Invoke(newState);
        }

        private void Require(UnityEngine.Object reference, string field)
        {
            if (reference == null)
                Debug.LogError($"[LevelManager] « {name} » : le champ « {field} » est vide dans l'Inspector.", this);
        }
    }
}
