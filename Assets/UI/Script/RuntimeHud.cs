using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tiny helper that creates on-screen TextMeshPro texts and overlays at runtime, so
/// gameplay scripts (interaction prompt, progress HUD, fear) still show something
/// when nobody has built a Canvas for them in the scene.
/// </summary>
public static class RuntimeHud
{
    private static Canvas _canvas;

    private static Canvas GetCanvas()
    {
        if (_canvas != null) return _canvas;

        var go = new GameObject("RuntimeHudCanvas");
        _canvas = go.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 100;

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return _canvas;
    }

    public static TextMeshProUGUI CreateText(string name, Vector2 anchor, Vector2 pivot, Vector2 anchoredPosition,
        Vector2 size, TextAlignmentOptions alignment, float fontSize)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(GetCanvas().transform, false);

        var rect = (RectTransform)go.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        var text = go.AddComponent<TextMeshProUGUI>();
        text.alignment = alignment;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.raycastTarget = false;
        text.text = string.Empty;
        return text;
    }

    /// <summary>Full-screen coloured image, drawn behind the texts (used for the scare flash).</summary>
    public static Image CreateOverlay(string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(GetCanvas().transform, false);

        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.SetAsFirstSibling();

        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}
