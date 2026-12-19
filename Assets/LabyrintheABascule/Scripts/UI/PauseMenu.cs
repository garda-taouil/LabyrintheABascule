using System;
using Labyrinthe.Gameplay;
using Labyrinthe.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Labyrinthe.UI
{
    /// <summary>
    /// Menu Pause : Time.timeScale = 0 fige la physique (la bille ne bouge plus, FixedUpdate
    /// n'est plus appelé) et le chronomètre (Time.deltaTime = 0). Reprendre remet timeScale à 1.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [Header("Références")]
        [SerializeField] private LevelManager level;
        [SerializeField] private UIPanel panel;
        [Tooltip("Action « Gameplay/Pause » (Échap, P, bouton Start).")]
        [SerializeField] private InputActionReference pauseAction;

        [Header("Boutons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button quitButton;
        [Tooltip("Petit bouton « pause » du HUD, pour la souris (facultatif).")]
        [SerializeField] private Button hudPauseButton;

        public bool IsPaused { get; private set; }
        public event Action<bool> PauseChanged;

        private void Awake()
        {
            Require(level, nameof(level));
            Require(panel, nameof(panel));
            Require(pauseAction, nameof(pauseAction));
            Require(resumeButton, nameof(resumeButton));
            Require(restartButton, nameof(restartButton));
            Require(mainMenuButton, nameof(mainMenuButton));
            Require(quitButton, nameof(quitButton));

            // Les boutons sont reliés par code : on voit dans le script ce que fait chaque bouton.
            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (restartButton != null) restartButton.onClick.AddListener(Restart);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GoToMainMenu);
            if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
            if (hudPauseButton != null) hudPauseButton.onClick.AddListener(Pause);
        }

        private void OnEnable()
        {
            if (pauseAction != null && pauseAction.action != null)
            {
                pauseAction.action.Enable();
                pauseAction.action.performed += OnPausePerformed;
            }
        }

        private void OnDisable()
        {
            if (pauseAction != null && pauseAction.action != null)
            {
                pauseAction.action.performed -= OnPausePerformed;
                pauseAction.action.Disable();
            }
            if (IsPaused)
            {
                // Sécurité : on ne quitte jamais une scène en laissant le jeu figé.
                IsPaused = false;
                Time.timeScale = 1f;
            }
        }

        private void OnPausePerformed(InputAction.CallbackContext context)
        {
            TogglePause();
        }

        public void TogglePause()
        {
            if (IsPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (IsPaused || level == null || !level.CanPause)
                return;
            if (GameManager.Instance != null && GameManager.Instance.IsLoading)
                return;

            IsPaused = true;
            Time.timeScale = 0f;
            panel.Show();
            if (EventSystem.current != null && resumeButton != null)
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
            PauseChanged?.Invoke(true);
        }

        public void Resume()
        {
            if (!IsPaused)
                return;

            IsPaused = false;
            Time.timeScale = 1f;
            panel.Hide();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            PauseChanged?.Invoke(false);
        }

        private void Restart()
        {
            IsPaused = false;
            level.RestartLevel(); // le GameManager remet Time.timeScale à 1 avant de recharger
        }

        private void GoToMainMenu()
        {
            IsPaused = false;
            if (GameManager.Instance != null) GameManager.Instance.LoadMainMenu();
        }

        private void QuitGame()
        {
            if (GameManager.Instance != null) GameManager.Instance.QuitGame();
        }

        private void Require(UnityEngine.Object reference, string field)
        {
            if (reference == null)
                Debug.LogError($"[PauseMenu] « {name} » : le champ « {field} » est vide dans l'Inspector.", this);
        }
    }
}
