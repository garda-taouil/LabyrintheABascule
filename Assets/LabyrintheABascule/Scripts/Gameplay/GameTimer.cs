using UnityEngine;

namespace Labyrinthe.Gameplay
{
    /// <summary>
    /// Chronomètre du niveau. Il additionne Time.deltaTime : quand Time.timeScale = 0 (pause),
    /// Time.deltaTime vaut 0 et le chronomètre s'arrête tout seul.
    /// </summary>
    public sealed class GameTimer : MonoBehaviour
    {
        public float Elapsed { get; private set; }
        public bool IsRunning { get; private set; }

        public void StartTimer()
        {
            IsRunning = true;
        }

        public void StopTimer()
        {
            IsRunning = false;
        }

        public void ResetTimer()
        {
            Elapsed = 0f;
        }

        private void Update()
        {
            if (IsRunning)
                Elapsed += Time.deltaTime;
        }
    }
}
