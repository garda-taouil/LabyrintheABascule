using System.Collections;
using Labyrinthe.Core;
using Labyrinthe.Gameplay;
using Labyrinthe.Managers;
using TMPro;
using UnityEngine;

namespace Labyrinthe.UI
{
    /// <summary>
    /// Interface pendant le jeu (HUD) : niveau, chronomètre, meilleur temps, chutes,
    /// checkpoints, rappel des commandes et grands messages (« 3, 2, 1 », « Checkpoint ! »).
    /// Elle ne modifie pas le jeu : elle écoute les événements et affiche.
    /// </summary>
    public sealed class LevelUI : MonoBehaviour
    {
        [Header("Source")]
        [SerializeField] private LevelManager level;

        [Header("Textes")]
        [SerializeField] private TMP_Text levelLabelText;
        [SerializeField] private TMP_Text levelTitleText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text bestTimeText;
        [SerializeField] private TMP_Text fallsText;
        [SerializeField] private TMP_Text checkpointText;
        [SerializeField] private TMP_Text controlsText;

        [Header("Message central")]
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private CanvasGroup messageGroup;

        // <mspace> : chiffres à chasse fixe, le chronomètre ne « tremble » pas quand les chiffres changent.
        private const string MonoOpen = "<mspace=0.6em>";
        private const string MonoClose = "</mspace>";

        private int lastDisplayedHundredths = -1;
        private Coroutine messageRoutine;

        private void Awake()
        {
            Require(level, nameof(level));
            Require(levelLabelText, nameof(levelLabelText));
            Require(levelTitleText, nameof(levelTitleText));
            Require(timerText, nameof(timerText));
            Require(bestTimeText, nameof(bestTimeText));
            Require(fallsText, nameof(fallsText));
            Require(checkpointText, nameof(checkpointText));
            Require(controlsText, nameof(controlsText));
            Require(messageText, nameof(messageText));
            Require(messageGroup, nameof(messageGroup));
            if (messageGroup != null) messageGroup.alpha = 0f;
        }

        private void OnEnable()
        {
            if (level == null) return;
            level.CountdownTick += OnCountdownTick;
            level.FallsChanged += OnFallsChanged;
            level.LevelCompleted += OnLevelCompleted;
            if (level.Respawn != null)
            {
                level.Respawn.CheckpointReached += OnCheckpointReached;
                level.Respawn.Respawned += OnRespawned;
            }
        }

        private void OnDisable()
        {
            if (level == null) return;
            level.CountdownTick -= OnCountdownTick;
            level.FallsChanged -= OnFallsChanged;
            level.LevelCompleted -= OnLevelCompleted;
            if (level.Respawn != null)
            {
                level.Respawn.CheckpointReached -= OnCheckpointReached;
                level.Respawn.Respawned -= OnRespawned;
            }
        }

        private void Start()
        {
            if (level == null) return;
            levelLabelText.text = $"NIVEAU {level.LevelNumber}";
            levelTitleText.text = level.LevelTitle;
            controlsText.text = "<b>ZQSD</b> / <b>WASD</b> / <b>Flèches</b> ou <b>stick gauche</b> : incliner   ·   <b>Échap</b> / <b>Start</b> : pause   ·   <b>R</b> : recommencer";
            RefreshBestTime();
            OnFallsChanged(0);
            OnCheckpointReached(0);
            timerText.text = MonoOpen + TimeFormatter.Format(0f) + MonoClose;
        }

        private void Update()
        {
            if (level == null || level.Timer == null) return;
            // On ne réécrit le texte que si les centièmes ont changé (moins de travail pour TextMeshPro).
            int hundredths = Mathf.FloorToInt(level.Timer.Elapsed * 100f);
            if (hundredths == lastDisplayedHundredths) return;
            lastDisplayedHundredths = hundredths;
            timerText.text = MonoOpen + TimeFormatter.Format(level.Timer.Elapsed) + MonoClose;
        }

        private void RefreshBestTime()
        {
            GameManager gm = GameManager.Instance;
            bool hasBest = false;
            float best = 0f;
            if (gm != null && gm.BestTimes != null)
                hasBest = gm.BestTimes.TryGetBest(level.LevelNumber, out best);
            bestTimeText.text = "Record  " + TimeFormatter.FormatOrEmpty(hasBest, best);
        }

        private void OnCountdownTick(int secondsLeft)
        {
            ShowMessage(secondsLeft > 0 ? secondsLeft.ToString() : "Partez !", secondsLeft > 0 ? 0.8f : 1.1f, 150f);
        }

        private void OnFallsChanged(int falls)
        {
            fallsText.text = falls.ToString();
        }

        private void OnCheckpointReached(int index)
        {
            int total = level.Respawn != null ? level.Respawn.CheckpointCount : 0;
            checkpointText.text = $"{index} / {total}";
            if (index > 0)
                ShowMessage($"Checkpoint {index} !", 1.2f, 90f);
        }

        private void OnRespawned(int checkpointIndex)
        {
            ShowMessage(checkpointIndex == 0 ? "Oups ! Retour au départ" : $"Oups ! Retour au checkpoint {checkpointIndex}", 1.3f, 70f);
        }

        private void OnLevelCompleted(LevelResult result)
        {
            RefreshBestTime();
        }

        private void ShowMessage(string text, float holdSeconds, float fontSize)
        {
            if (messageText == null || messageGroup == null) return;
            messageText.text = text;
            messageText.fontSize = fontSize;
            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageRoutine = StartCoroutine(MessageRoutine(holdSeconds));
        }

        private IEnumerator MessageRoutine(float holdSeconds)
        {
            const float fadeIn = 0.15f;
            const float fadeOut = 0.35f;
            Transform tr = messageText.transform;
            float t = 0f;
            while (t < fadeIn)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / fadeIn);
                messageGroup.alpha = k;
                tr.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, k);
                yield return null;
            }
            messageGroup.alpha = 1f;
            tr.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(holdSeconds);

            t = 0f;
            while (t < fadeOut)
            {
                t += Time.unscaledDeltaTime;
                messageGroup.alpha = 1f - Mathf.Clamp01(t / fadeOut);
                yield return null;
            }
            messageGroup.alpha = 0f;
            messageRoutine = null;
        }

        private void Require(Object reference, string field)
        {
            if (reference == null)
                Debug.LogError($"[LevelUI] « {name} » : le champ « {field} » est vide dans l'Inspector.", this);
        }
    }
}
