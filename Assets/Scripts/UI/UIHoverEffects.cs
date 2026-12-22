using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ghost
{
    public class UIHoverEffects : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        [SerializeField] float hoverScale = 1.03f;
        [SerializeField] float pressScale = 0.97f;
        [SerializeField] float speed = 16f;
        [SerializeField] UiSound clickSound = UiSound.Click;
        [SerializeField] Graphic targetGraphic;
        [SerializeField] Color normalColor = Color.white;
        [SerializeField] Color hoverColor = new Color(0.369f, 0.918f, 0.831f, 1f);
        [SerializeField] bool tintOnHover;

        bool hovered;
        bool pressed;
        Selectable selectable;

        public void Configure(UiSound sound, float hover = 1.03f, Graphic graphicToTint = null, Color? baseCol = null, Color? highlightCol = null)
        {
            clickSound = sound;
            hoverScale = hover;
            if (graphicToTint != null)
            {
                targetGraphic = graphicToTint;
                tintOnHover = true;
                normalColor = baseCol ?? graphicToTint.color;
                hoverColor = highlightCol ?? UITheme.AccentCyan;
            }
        }

        void Awake()
        {
            selectable = GetComponent<Selectable>();
        }

        void OnDisable()
        {
            hovered = false;
            pressed = false;
            transform.localScale = Vector3.one;
            if (tintOnHover && targetGraphic != null)
                targetGraphic.color = normalColor;
        }

        void Update()
        {
            bool interactable = selectable == null || selectable.interactable;
            float target = !interactable ? 1f : (pressed ? pressScale : (hovered ? hoverScale : 1f));
            Vector3 desired = new Vector3(target, target, 1f);
            transform.localScale = Vector3.Lerp(transform.localScale, desired, Mathf.Clamp01(Time.unscaledDeltaTime * speed));

            if (tintOnHover && targetGraphic != null)
            {
                Color buttonColor = hovered && interactable ? hoverColor : normalColor;
                targetGraphic.color = Color.Lerp(targetGraphic.color, buttonColor, Mathf.Clamp01(Time.unscaledDeltaTime * speed));
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (selectable != null && !selectable.interactable) return;
            hovered = true;
            AudioDirector.Instance?.PlayUi(UiSound.Hover);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (selectable != null && !selectable.interactable) return;
            pressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pressed = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (selectable != null && !selectable.interactable) return;
            AudioDirector.Instance?.PlayUi(clickSound);
        }
    }
}
