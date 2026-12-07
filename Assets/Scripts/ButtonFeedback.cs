using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Gives buttons a small scale bounce on hover and press. Uses unscaled time so it works while paused.
public class ButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    const float HoverScale = 1.05f;
    const float PressScale = 0.95f;

    Selectable selectable;
    float target = 1f;
    bool hovered;

    void Awake() => selectable = GetComponent<Selectable>();

    void OnDisable()
    {
        hovered = false;
        target = 1f;
        transform.localScale = Vector3.one;
    }

    bool Interactable => selectable == null || selectable.IsInteractable();

    public void OnPointerEnter(PointerEventData e) { hovered = true; target = Interactable ? HoverScale : 1f; }
    public void OnPointerExit(PointerEventData e) { hovered = false; target = 1f; }
    public void OnPointerDown(PointerEventData e) { if (Interactable) target = PressScale; }
    public void OnPointerUp(PointerEventData e) { target = hovered && Interactable ? HoverScale : 1f; }

    void Update()
    {
        float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime));
        transform.localScale = new Vector3(s, s, 1f);
    }
}
