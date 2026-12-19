using System.Collections;
using Labyrinthe.Core;
using Labyrinthe.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Labyrinthe.UI
{
    /// <summary>
    /// Menu principal : Jouer (nouvelle partie au niveau 1), choisir un niveau,
    /// voir les meilleurs temps, effacer les records (avec confirmation) et quitter.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        [Header("Boutons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button[] levelButtons = new Button[0];
        [SerializeField] private Button resetRecordsButton;
        [SerializeField] private TMP_Text resetRecordsLabel;
        [SerializeField] private Button quitButton;

        [Header("Meilleurs temps")]
        [Tooltip("Un texte par niveau, dans l'ordre.")]
        [SerializeField] private TMP_Text[] levelBestTexts = new TMP_Text[0];
        [SerializeField] private TMP_Text totalBestText;

        private const string ResetLabel = "Effacer les records";
        private const string ConfirmLabel = "Confirmer l'effacement ?";
        private bool waitingConfirmation;
        private Coroutine confirmationTimeout;

        private void Awake()
        {
            if (playButton == null) Debug.LogError("[MainMenu] Le champ « playButton » est vide.", this);
            if (resetRecordsButton == null) Debug.LogError("[MainMenu] Le champ « resetRecordsButton » est vide.", this);
            if (resetRecordsLabel == null) Debug.LogError("[MainMenu] Le champ « resetRecordsLabel » est vide.", this);
            if (quitButton == null) Debug.LogError("[MainMenu] Le champ « quitButton » est vide.", this);
            if (totalBestText == null) Debug.LogError("[MainMenu] Le champ « totalBestText » est vide.", this);
            if (levelButtons.Length != levelBestTexts.Length)
                Debug.LogError("[MainMenu] « levelButtons » et « levelBestTexts » doivent avoir la même taille.", this);

            if (playButton != null) playButton.onClick.AddListener(Play);
            if (resetRecordsButton != null) resetRecordsButton.onClick.AddListener(OnResetClicked);
            if (quitButton != null) quitButton.onClick.AddListener(Quit);

            for (int i = 0; i < levelButtons.Length; i++)
            {
                int levelNumber = i + 1; // copie locale : chaque bouton garde SON numéro
                if (levelButtons[i] != null)
                    levelButtons[i].onClick.AddListener(() => LoadLevel(levelNumber));
                else
                    Debug.LogError($"[MainMenu] levelButtons[{i}] est vide.", this);
            }
        }

        private void Start()
        {
            if (GameManager.Instance == null)
                Debug.LogError("[MainMenu] Aucun GameManager dans la scène : ajoutez le prefab GameManager.", this);
            RefreshBestTimes();
            if (EventSystem.current != null && playButton != null)
                EventSystem.current.SetSelectedGameObject(playButton.gameObject);
        }

        private void RefreshBestTimes()
        {
            GameManager gm = GameManager.Instance;
            float total = 0f;
            bool allDone = gm != null;
            for (int i = 0; i < levelBestTexts.Length; i++)
            {
                bool has = false;
                float best = 0f;
                if (gm != null && gm.BestTimes != null && i < gm.LevelCount)
                    has = gm.BestTimes.TryGetBest(i + 1, out best);
                if (levelBestTexts[i] != null)
                    levelBestTexts[i].text = TimeFormatter.FormatOrEmpty(has, best);
                allDone &= has;
                total += best;
            }
            if (totalBestText != null)
                totalBestText.text = TimeFormatter.FormatOrEmpty(allDone && levelBestTexts.Length > 0, total);
        }

        private void Play()
        {
            if (GameManager.Instance != null) GameManager.Instance.StartNewRun();
        }

        private void LoadLevel(int levelNumber)
        {
            if (GameManager.Instance != null) GameManager.Instance.LoadLevel(levelNumber);
        }

        private void Quit()
        {
            if (GameManager.Instance != null) GameManager.Instance.QuitGame();
        }

        private void OnResetClicked()
        {
            if (!waitingConfirmation)
            {
                // Premier clic : on demande confirmation pendant 3 secondes.
                waitingConfirmation = true;
                resetRecordsLabel.text = ConfirmLabel;
                confirmationTimeout = StartCoroutine(CancelConfirmationAfter(3f));
                return;
            }

            if (confirmationTimeout != null) StopCoroutine(confirmationTimeout);
            waitingConfirmation = false;
            resetRecordsLabel.text = ResetLabel;
            if (GameManager.Instance != null) GameManager.Instance.ClearAllBestTimes();
            RefreshBestTimes();
        }

        private IEnumerator CancelConfirmationAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            waitingConfirmation = false;
            resetRecordsLabel.text = ResetLabel;
            confirmationTimeout = null;
        }
    }
}
