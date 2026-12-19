using System;
using System.Collections;
using Labyrinthe.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Labyrinthe.Managers
{
    /// <summary>
    /// GameManager unique et persistant (DontDestroyOnLoad).
    ///
    /// - Un exemplaire (prefab) est posé dans CHAQUE scène, pour pouvoir lancer n'importe quelle
    ///   scène directement depuis l'éditeur. Au chargement d'une scène, le nouvel exemplaire
    ///   voit qu'il en existe déjà un et se détruit : il n'y en a jamais deux.
    /// - Il gère la progression (niveau courant, niveau suivant d'après la liste des Build Profiles),
    ///   les meilleurs temps (PlayerPrefs, une clé par niveau), les changements de scène
    ///   et les données de la partie en cours (temps et chutes de chaque niveau).
    ///
    /// Ordre attendu dans Build Profiles : 0 MainMenu, 1 Level1, 2 Level2, 3 Level3, 4 EndScreen.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Organisation des scènes (index dans Build Profiles)")]
        [SerializeField, Min(0)] private int mainMenuBuildIndex = 0;
        [SerializeField, Min(0)] private int firstLevelBuildIndex = 1;
        [SerializeField, Min(1)] private int levelCount = 3;
        [Tooltip("Scène affichée après le dernier niveau (écran de fin).")]
        [SerializeField, Min(0)] private int endScreenBuildIndex = 4;

        [Header("Transitions")]
        [SerializeField] private ScreenFader fader;
        [SerializeField, Range(0f, 2f)] private float fadeDuration = 0.4f;

        private BestTimeBook bestTimes;
        private float[] runTimes;
        private int[] runFalls;
        private bool isLoading;

        /// <summary>Niveau affiché (1..LevelCount), ou 0 hors des niveaux (menu, écran de fin).</summary>
        public int CurrentLevel { get; private set; }
        public int LevelCount => levelCount;
        public BestTimeBook BestTimes => bestTimes;
        public bool IsLoading => isLoading;

        /// <summary>Un niveau vient d'être terminé.</summary>
        public event Action<LevelResult> LevelCompleted;
        /// <summary>Les records viennent d'être effacés (menu principal).</summary>
        public event Action BestTimesCleared;

        /// <summary>
        /// Remet la référence statique à zéro au lancement du mode Play, même si le rechargement
        /// du domaine est désactivé (Project Settings > Editor > Enter Play Mode Options).
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        private void Awake()
        {
            // --- Singleton : un seul GameManager dans toute l'application ---
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            bestTimes = new BestTimeBook(new PlayerPrefsBestTimeStorage());
            runTimes = new float[levelCount];
            runFalls = new int[levelCount];

            if (fader == null)
                Debug.LogError($"[GameManager] Le champ « Fader » est vide sur « {name} » : les transitions seront instantanées.", this);

            SceneManager.sceneLoaded += OnSceneLoaded;
            CurrentLevel = LevelNumberFromBuildIndex(SceneManager.GetActiveScene().buildIndex);
            CheckBuildProfile();
        }

        private void Start()
        {
            // Sécurité pour la toute première scène : si l'écran est encore noir, on l'éclaircit.
            if (Instance == this && fader != null && !isLoading)
                fader.FadeIn(fadeDuration);
        }

        private void OnDestroy()
        {
            if (Instance != this)
                return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Time.timeScale = 1f; // sécurité : on ne garde jamais une pause d'une scène à l'autre
            CurrentLevel = LevelNumberFromBuildIndex(scene.buildIndex);
            isLoading = false;
            if (fader != null)
                fader.FadeIn(fadeDuration);
        }

        // ------------------------------------------------------------------ Progression

        /// <summary>
        /// Enregistre un niveau terminé : 1) mémorise le temps, 2) le compare au record,
        /// 3) sauvegarde le record s'il est battu (PlayerPrefs). Le chargement du niveau suivant
        /// est demandé ensuite par l'écran de victoire (LoadNextLevel).
        /// </summary>
        public LevelResult CompleteLevel(int level, float time, int falls)
        {
            if (level < 1 || level > levelCount)
                throw new ArgumentOutOfRangeException(nameof(level), $"Niveau {level} hors de 1..{levelCount}.");

            runTimes[level - 1] = time;
            runFalls[level - 1] = falls;

            bool hadRecord = bestTimes.TryGetBest(level, out _);
            bool isRecord = bestTimes.Submit(level, time);
            bestTimes.TryGetBest(level, out float best);

            var result = new LevelResult(level, time, best, isRecord, hadRecord, falls, level >= levelCount);
            LevelCompleted?.Invoke(result);
            return result;
        }

        /// <summary>Temps réalisé pendant la partie en cours (0 si le niveau n'a pas été terminé).</summary>
        public float GetRunTime(int level) => IsValidLevel(level) ? runTimes[level - 1] : 0f;
        public int GetRunFalls(int level) => IsValidLevel(level) ? runFalls[level - 1] : 0;

        public void ClearAllBestTimes()
        {
            bestTimes.ClearAll(levelCount);
            BestTimesCleared?.Invoke();
        }

        // ------------------------------------------------------------------ Changements de scène

        /// <summary>Nouvelle partie : efface les temps de la partie et charge le niveau 1.</summary>
        public void StartNewRun()
        {
            Array.Clear(runTimes, 0, runTimes.Length);
            Array.Clear(runFalls, 0, runFalls.Length);
            LoadLevel(1);
        }

        public void LoadLevel(int level)
        {
            if (!IsValidLevel(level))
            {
                Debug.LogError($"[GameManager] Niveau {level} inexistant (1..{levelCount}).", this);
                return;
            }
            LoadBuildIndex(firstLevelBuildIndex + level - 1);
        }

        /// <summary>Charge la scène suivante de la liste des Build Profiles (après Level3 : l'écran de fin).</summary>
        public void LoadNextLevel()
        {
            int current = SceneManager.GetActiveScene().buildIndex;
            int next = current + 1;
            if (CurrentLevel >= levelCount || next >= SceneManager.sceneCountInBuildSettings)
                next = endScreenBuildIndex;
            LoadBuildIndex(next);
        }

        public void ReloadCurrentLevel()
        {
            LoadBuildIndex(SceneManager.GetActiveScene().buildIndex);
        }

        public void LoadMainMenu()
        {
            LoadBuildIndex(mainMenuBuildIndex);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void LoadBuildIndex(int buildIndex)
        {
            if (isLoading)
                return; // un double-clic ne lance pas deux chargements

            if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
            {
                Debug.LogError($"[GameManager] Index de scène {buildIndex} absent de la liste des Build Profiles.", this);
                return;
            }

            isLoading = true;
            Time.timeScale = 1f;
            StartCoroutine(LoadRoutine(buildIndex));
        }

        private IEnumerator LoadRoutine(int buildIndex)
        {
            if (fader != null)
                yield return fader.FadeOut(fadeDuration);
            SceneManager.LoadScene(buildIndex);
        }

        // ------------------------------------------------------------------ Outils

        private bool IsValidLevel(int level) => level >= 1 && level <= levelCount;

        /// <summary>Numéro de niveau (1, 2, 3) d'une scène d'après son index dans Build Profiles ; 0 si ce n'est pas un niveau.</summary>
        public int LevelNumberFromBuildIndex(int buildIndex)
        {
            int level = buildIndex - firstLevelBuildIndex + 1;
            return IsValidLevel(level) ? level : 0;
        }

        private void CheckBuildProfile()
        {
            int needed = Mathf.Max(endScreenBuildIndex, firstLevelBuildIndex + levelCount - 1, mainMenuBuildIndex) + 1;
            if (SceneManager.sceneCountInBuildSettings < needed)
                Debug.LogError($"[GameManager] Build Profiles ne contient que {SceneManager.sceneCountInBuildSettings} scène(s), {needed} attendues (MainMenu, Level1..3, EndScreen). Lancez le menu Labyrinthe > Construire tout le projet.", this);
        }
    }
}
