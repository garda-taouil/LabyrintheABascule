using System.Collections;
using Labyrinthe.Core;
using Labyrinthe.Gameplay;
using Labyrinthe.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Labyrinthe.UI
{
    /// <summary>
    /// Écran de victoire d'un niveau : temps, meilleur temps, chutes, « Nouveau record ! ».
    /// Le niveau suivant se charge avec le bouton « Continuer » ou automatiquement après quelques secondes.
    /// </summary>
    public sealed class VictoryPanel : MonoBehaviour
    {
        [Header("Source")]
        [SerializeField] private LevelManager level;
        [SerializeField] private UIPanel panel;

        [Header("Textes")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text bestTimeText;
        [SerializeField] private TMP_Text fallsText;
        [SerializeField] private GameObject recordBadge;
        [SerializeField] private TMP_Text autoContinueText;

        [Header("Boutons")]
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text continueButtonLabel;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Suite automatique")]
        [Tooltip("0 = pas de suite automatique.")]
        [SerializeField, Range(0f, 20f)] private float autoContinueSeconds = 8f;

        private Coroutine autoContinue;

        private void Awake()
        {
            Require(level, nameof(level));
            Require(panel, nameof(panel));
            Require(titleText, nameof(titleText));
            Require(timeText, nameof(timeText));
            Require(bestTimeText, nameof(bestTimeText));
            Require(fallsText, nameof(fallsText));
            Require(recordBadge, nameof(recordBadge));
            Require(autoContinueText, nameof(autoContinueText));
            Require(continueButton, nameof(continueButton));
            Require(continueButtonLabel, nameof(continueButtonLabel));
            Require(replayButton, nameof(replayButton));
            Require(mainMenuButton, nameof(mainMenuButton));

            if (continueButton != null) continueButton.onClick.AddListener(Continue);
            if (replayButton != null) replayButton.onClick.AddListener(Replay);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GoToMainMenu);
        }

        private void OnEnable()
        {
            if (level != null) level.LevelCompleted += Show;
        }

        private void OnDisable()
        {
            if (level != null) level.LevelCompleted -= Show;
        }

        private void Show(LevelResult result)
        {
            titleText.text = result.IsLastLevel ? "Dernier niveau terminé !" : $"Niveau {result.Level} terminé !";
            timeText.text = TimeFormatter.Format(result.Time);
            bestTimeText.text = TimeFormatter.Format(result.BestTime);
            fallsText.text = result.Falls.ToString();
            recordBadge.SetActive(result.IsNewRecord);
            continueButtonLabel.text = result.IsLastLevel ? "Voir le bilan" : "Niveau suivant";

            panel.Show();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(continueButton.gameObject);

            if (autoContinue != null) StopCoroutine(autoContinue);
            autoContinue = autoContinueSeconds > 0f ? StartCoroutine(AutoContinueRoutine()) : null;
            if (autoContinue == null) autoContinueText.text = string.Empty;
        }

        private IEnumerator AutoContinueRoutine()
        {
            float remaining = autoContinueSeconds;
            while (remaining > 0f)
            {
                autoContinueText.text = $"Suite automatique dans {Mathf.CeilToInt(remaining)} s";
                remaining -= Time.unscaledDeltaTime;
                yield return null;
            }
            autoContinue = null;
            Continue();
        }

        private void StopAutoContinue()
        {
            if (autoContinue != null) StopCoroutine(autoContinue);
            autoContinue = null;
            autoContinueText.text = string.Empty;
        }

        private void Continue()
        {
            StopAutoContinue();
            if (GameManager.Instance != null) GameManager.Instance.LoadNextLevel();
        }

        private void Replay()
        {
            StopAutoContinue();
            level.RestartLevel();
        }

        private void GoToMainMenu()
        {
            StopAutoContinue();
            if (GameManager.Instance != null) GameManager.Instance.LoadMainMenu();
        }

        private void Require(Object reference, string field)
        {
            if (reference == null)
                Debug.LogError($"[VictoryPanel] « {name} » : le champ « {field} » est vide dans l'Inspector.", this);
        }
    }
}
