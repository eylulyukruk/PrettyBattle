using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PrettyBattle.UI
{
    public class UIButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float hoverScale = 1.045f;
        [SerializeField] private float pressScale = 0.96f;
        [SerializeField] private float lerpSpeed = 14f;

        private Selectable selectable;
        private Vector3 baseScale = Vector3.one;
        private Vector3 targetScale = Vector3.one;
        private bool isHovered;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            baseScale = transform.localScale;
            targetScale = baseScale;
        }

        private void OnEnable()
        {
            isHovered = false;
            targetScale = baseScale;
            transform.localScale = baseScale;
        }

        private void Update()
        {
            if (selectable != null && !selectable.interactable)
            {
                targetScale = baseScale;
            }
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * lerpSpeed);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (selectable != null && !selectable.interactable) return;
            isHovered = true;
            targetScale = baseScale * hoverScale;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            targetScale = baseScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (selectable != null && !selectable.interactable) return;
            targetScale = baseScale * pressScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (selectable != null && !selectable.interactable) return;
            targetScale = isHovered ? baseScale * hoverScale : baseScale;
        }
    }
}
