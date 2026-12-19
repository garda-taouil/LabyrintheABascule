using System.Collections;
using UnityEngine;

namespace Labyrinthe.UI
{
    /// <summary>
    /// Affiche / masque un panneau avec un fondu et un léger zoom.
    /// Le temps NON mis à l'échelle est utilisé : l'animation fonctionne aussi pendant la pause.
    /// Le GameObject reste actif ; on joue sur le CanvasGroup (alpha, clics, navigation).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UIPanel : MonoBehaviour
    {
        [SerializeField] private bool startVisible;
        [SerializeField, Range(0.05f, 1f)] private float duration = 0.22f;
        [Tooltip("Partie du panneau qui zoome (souvent la carte centrale). Facultatif.")]
        [SerializeField] private RectTransform content;

        private CanvasGroup group;
        private Coroutine running;

        public bool IsVisible { get; private set; }

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            SetVisibleImmediate(startVisible);
        }

        public void Show() => Animate(true);
        public void Hide() => Animate(false);

        public void SetVisibleImmediate(bool visible)
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (running != null) StopCoroutine(running);
            running = null;
            IsVisible = visible;
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            if (content != null) content.localScale = Vector3.one;
        }

        private void Animate(bool visible)
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            IsVisible = visible;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            if (running != null) StopCoroutine(running);
            if (!isActiveAndEnabled)
            {
                SetVisibleImmediate(visible);
                return;
            }
            running = StartCoroutine(AnimateRoutine(visible ? 1f : 0f));
        }

        private IEnumerator AnimateRoutine(float targetAlpha)
        {
            float startAlpha = group.alpha;
            float startScale = content != null ? content.localScale.x : 1f;
            float targetScale = targetAlpha > 0.5f ? 1f : 0.94f;
            if (targetAlpha > 0.5f && startAlpha < 0.01f) startScale = 0.92f;

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / duration);
                group.alpha = Mathf.Lerp(startAlpha, targetAlpha, k);
                if (content != null)
                    content.localScale = Vector3.one * Mathf.Lerp(startScale, targetScale, k);
                yield return null;
            }

            group.alpha = targetAlpha;
            if (content != null) content.localScale = Vector3.one;
            running = null;
        }
    }
}
