using Labyrinthe.Core;
using Labyrinthe.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Labyrinthe.UI
{
    /// <summary>
    /// Écran de fin, affiché après le troisième niveau : temps de la partie et records de chaque niveau.
    /// </summary>
    public sealed class EndScreen : MonoBehaviour
    {
        [Header("Tableau (un texte par niveau)")]
        [SerializeField] private TMP_Text[] runTimeTexts = new TMP_Text[0];
        [SerializeField] private TMP_Text[] bestTimeTexts = new TMP_Text[0];
        [SerializeField] private TMP_Text totalRunText;
        [SerializeField] private TMP_Text totalBestText;
        [SerializeField] private TMP_Text summaryText;

        [Header("Boutons")]
        [SerializeField] private Button replayButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button quitButton;

        private void Awake()
        {
            if (replayButton == null || mainMenuButton == null || quitButton == null)
                Debug.LogError("[EndScreen] Un des boutons est vide dans l'Inspector.", this);
            if (totalRunText == null || totalBestText == null || summaryText == null)
                Debug.LogError("[EndScreen] Un des textes de total est vide dans l'Inspector.", this);

            if (replayButton != null) replayButton.onClick.AddListener(Replay);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GoToMainMenu);
            if (quitButton != null) quitButton.onClick.AddListener(Quit);
        }

        private static void Replay()
        {
            if (GameManager.Instance != null) GameManager.Instance.StartNewRun();
        }

        private static void GoToMainMenu()
        {
            if (GameManager.Instance != null) GameManager.Instance.LoadMainMenu();
        }

        private static void Quit()
        {
            if (GameManager.Instance != null) GameManager.Instance.QuitGame();
        }

        private void Start()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null)
            {
                Debug.LogError("[EndScreen] Aucun GameManager : ajoutez le prefab GameManager à la scène.", this);
                return;
            }

            float totalRun = 0f, totalBest = 0f;
            int totalFalls = 0;
            bool runComplete = true, bestComplete = true;

            for (int i = 0; i < gm.LevelCount; i++)
            {
                int level = i + 1;
                float run = gm.GetRunTime(level);
                bool hasRun = run > 0f;
                bool hasBest = gm.BestTimes.TryGetBest(level, out float best);

                if (i < runTimeTexts.Length && runTimeTexts[i] != null)
                    runTimeTexts[i].text = TimeFormatter.FormatOrEmpty(hasRun, run);
                if (i < bestTimeTexts.Length && bestTimeTexts[i] != null)
                    bestTimeTexts[i].text = TimeFormatter.FormatOrEmpty(hasBest, best);

                runComplete &= hasRun;
                bestComplete &= hasBest;
                totalRun += run;
                totalBest += best;
                totalFalls += gm.GetRunFalls(level);
            }

            totalRunText.text = TimeFormatter.FormatOrEmpty(runComplete, totalRun);
            totalBestText.text = TimeFormatter.FormatOrEmpty(bestComplete, totalBest);
            summaryText.text = runComplete
                ? $"Les {gm.LevelCount} labyrinthes sont terminés en {TimeFormatter.Format(totalRun)} avec {totalFalls} chute(s)."
                : "Bravo ! Terminez les trois niveaux d'une traite pour obtenir un temps total.";

            if (EventSystem.current != null && replayButton != null)
                EventSystem.current.SetSelectedGameObject(replayButton.gameObject);
        }
    }
}
