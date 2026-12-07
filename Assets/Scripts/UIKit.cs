using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Small helpers for building uGUI screens from code with one shared palette.
public static class UIKit
{
    public static readonly Color Navy = Hex("1D1A2F");
    public static readonly Color Panel = Hex("2B2640");
    public static readonly Color PanelLight = Hex("3A3456");
    public static readonly Color Orange = Hex("FF7A1A");
    public static readonly Color Yellow = Hex("FFD23F");
    public static readonly Color Water = Hex("3FC1FF");
    public static readonly Color Red = Hex("E63946");
    public static readonly Color Green = Hex("4CD964");
    public static readonly Color Money = Hex("38FF00");
    public static readonly Color Locked = Hex("55506A");
    public static readonly Color TextLight = Hex("F4F1FF");
    public static readonly Color TextDim = Hex("A9A3C4");
    public static readonly Color Dim = new Color(0f, 0f, 0f, 0.7f);

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }

    public static Canvas CreateCanvas(string name, int sortingOrder, bool withEventSystem = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (withEventSystem) EnsureEventSystem();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null || Object.FindAnyObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    public static void Stretch(RectTransform rt, float padding = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
    }

    public static Image Image(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    // A box with a darker border and drop shadow, matching the chunky pixel-art look.
    public static Image Box(Transform parent, string name, Color fill, Color border, float borderSize = 6f)
    {
        var outer = Image(parent, name, border);
        var shadow = outer.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(6f, -6f);

        var inner = Image(outer.transform, "Fill", fill);
        inner.raycastTarget = false;
        Stretch(inner.rectTransform, borderSize);
        return outer;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.fontStyle = FontStyles.Bold;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        return tmp;
    }

    // Text that fills its parent box exactly, so it can never drift out of alignment.
    public static TextMeshProUGUI FillText(Transform parent, string text, float size, Color color, float padding = 8f,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var tmp = Text(parent, "Label", text, size, color, alignment);
        Stretch(tmp.rectTransform, padding);
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 12f;
        tmp.fontSizeMax = size;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }

    public static Button Button(Transform parent, string name, string label, Color color, UnityAction onClick,
        float fontSize = 40f)
    {
        var box = Box(parent, name, color, Color.Lerp(color, Color.black, 0.45f));
        var button = box.gameObject.AddComponent<Button>();
        button.targetGraphic = box;

        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
        colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 1f);
        colors.colorMultiplier = 1.2f;
        button.colors = colors;

        box.gameObject.AddComponent<ButtonFeedback>();

        if (onClick != null) button.onClick.AddListener(onClick);
        FillText(box.transform, label, fontSize, TextLight, 14f);
        return button;
    }

    public static void SetButtonLabel(Button button, string label)
    {
        var tmp = button.GetComponentInChildren<TextMeshProUGUI>();
        if (tmp != null) tmp.text = label;
    }

    public static void SetButtonColor(Button button, Color color)
    {
        var fill = button.transform.Find("Fill");
        if (fill != null) fill.GetComponent<Image>().color = color;
        button.targetGraphic.color = Color.Lerp(color, Color.black, 0.45f);
    }

    // Full-screen dimmer that blocks clicks to whatever is behind it.
    public static RectTransform Overlay(Transform canvas, string name)
    {
        var dim = Image(canvas, name, Dim);
        Stretch(dim.rectTransform);
        return dim.rectTransform;
    }
}
