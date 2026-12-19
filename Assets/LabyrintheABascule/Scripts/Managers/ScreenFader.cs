using System.Collections;
using UnityEngine;

namespace Labyrinthe.Managers
{
    /// <summary>
    /// Fondu au noir entre les scènes. Utilise le temps NON mis à l'échelle
    /// (Time.unscaledDeltaTime) pour fonctionner même quand le jeu est en pause.
    /// Placé sur un Canvas enfant du GameManager : il survit donc aux changements de scène.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ScreenFader : MonoBehaviour
    {
        private CanvasGroup group;
        private Coroutine running;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 1f;          // le jeu démarre sur un écran noir…
            group.blocksRaycasts = true;
        }

        /// <summary>…puis s'éclaircit (appelé par le GameManager après chaque chargement).</summary>
        public void FadeIn(float duration)
        {
            if (running != null) StopCoroutine(running);
            running = StartCoroutine(FadeTo(0f, duration));
        }

        /// <summary>Assombrit l'écran ; « yield return » attend la fin du fondu.</summary>
        public IEnumerator FadeOut(float duration)
        {
            if (running != null) StopCoroutine(running);
            running = null;
            yield return FadeTo(1f, duration);
        }

        private IEnumerator FadeTo(float target, float duration)
        {
            group.blocksRaycasts = true;
            float start = group.alpha;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            group.alpha = target;
            group.blocksRaycasts = target > 0.01f;
            running = null;
        }
    }
}
