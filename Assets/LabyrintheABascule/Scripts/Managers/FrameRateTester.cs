using UnityEngine;
using UnityEngine.InputSystem;

namespace Labyrinthe.Managers
{
    /// <summary>
    /// Outil de test (règle commune du cours) : changer la cadence d'images pendant le jeu
    /// pour vérifier que tout est indépendant du nombre d'images par seconde.
    /// F1 = 30 i/s · F2 = 144 i/s · F3 = sans limite. Placé sur le prefab GameManager.
    /// </summary>
    public sealed class FrameRateTester : MonoBehaviour
    {
        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.f1Key.wasPressedThisFrame) SetRate(30);
            else if (keyboard.f2Key.wasPressedThisFrame) SetRate(144);
            else if (keyboard.f3Key.wasPressedThisFrame) SetRate(-1);
        }

        private static void SetRate(int framesPerSecond)
        {
            QualitySettings.vSyncCount = 0; // sinon targetFrameRate est ignoré
            Application.targetFrameRate = framesPerSecond;
            Debug.Log(framesPerSecond > 0
                ? $"[FrameRateTester] Cadence limitée à {framesPerSecond} images/s."
                : "[FrameRateTester] Cadence sans limite.");
        }
    }
}
