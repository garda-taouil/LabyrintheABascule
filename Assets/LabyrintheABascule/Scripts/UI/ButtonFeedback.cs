using UnityEngine;
using UnityEngine.EventSystems;

namespace Labyrinthe.UI
{
    /// <summary>
    /// Petit grossissement d'un bouton survolé (souris) ou sélectionné (clavier / manette).
    /// Animation en temps non mis à l'échelle : elle marche aussi dans le menu Pause.
    /// </summary>
    public sealed class ButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField, Range(1f, 1.3f)] private float highlightScale = 1.06f;
        [SerializeField, Range(1f, 30f)] private float speed = 14f;

        private bool hovered;
        private bool selected;

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        public void OnPointerExit(PointerEventData eventData) => hovered = false;
        public void OnSelect(BaseEventData eventData) => selected = true;
        public void OnDeselect(BaseEventData eventData) => selected = false;

        private void OnDisable()
        {
            hovered = false;
            selected = false;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            float target = hovered || selected ? highlightScale : 1f;
            float current = transform.localScale.x;
            float next = Mathf.Lerp(current, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(next, next, 1f);
        }
    }
}
