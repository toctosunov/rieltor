using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProgressHUD : MonoBehaviour
{
    public TextMeshProUGUI progressText;
    HouseConditionTracker tracker;
    RectTransform panel;
    readonly RectTransform[] fills = new RectTransform[3];
    readonly TextMeshProUGUI[] values = new TextMeshProUGUI[3];
    readonly float[] targets = new float[3];
    readonly float[] current = new float[3];
    readonly Sprite[] art = new Sprite[4];
    int lastFear = -1;
    float lastScale;

    IEnumerator Start()
    {
        if (!progressText) yield break;
        Build();
        while (HouseRuntimeState.CurrentHouseCondition == null) yield return null;
        tracker = HouseRuntimeState.CurrentHouseCondition;
        tracker.OnProgressChanged += Refresh;
        Refresh();
        for (int i = 0; i < 2; i++) SetWidth(i, targets[i]);
    }

    void OnDestroy()
    {
        if (tracker != null) tracker.OnProgressChanged -= Refresh;
        foreach (var sprite in art)
        {
            if (!sprite) continue;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }

    void Refresh()
    {
        targets[0] = Mathf.Clamp01(tracker.CleanlinessPercent / 100);
        targets[1] = Mathf.Clamp01(tracker.GhostClearPercent / 100);
        for (int i = 0; i < 2; i++)
            values[i].text = Mathf.RoundToInt(targets[i] * 100) + "%";
    }

    void LateUpdate()
    {
        if (!panel) return;
        Fit();
        var fear = PlayerFear.Instance;
        targets[2] = fear ? Mathf.Clamp01(fear.Fear / Mathf.Max(1, fear.maxFear)) : 0;
        int percent = Mathf.RoundToInt(targets[2] * 100);
        if (percent != lastFear)
        {
            lastFear = percent;
            values[2].text = percent + "%";
        }
        for (int i = 0; i < 3; i++)
            if (current[i] != targets[i])
                SetWidth(i, Mathf.MoveTowards(current[i], targets[i], Time.deltaTime * 2.8f));
    }

    void SetWidth(int i, float amount)
    {
        current[i] = amount;
        fills[i].sizeDelta = new Vector2(232 * amount, 6);
    }

    void Fit()
    {
        var size = ((RectTransform)panel.parent).rect.size;
        float scale = Mathf.Clamp(Mathf.Min(size.x / 1440, size.y / 900), .76f, 1.5f);
        scale = Mathf.Min(scale, size.x / 348);
        if (Mathf.Approximately(scale, lastScale)) return;
        lastScale = scale;
        panel.localScale = Vector3.one * scale;
        panel.anchoredPosition = new Vector2(24, -24) * scale;
    }

    void Build()
    {
        var original = progressText.rectTransform;
        progressText.enabled = false;
        var hud = GameHUD.Instance;
        bool showFear = hud && hud.fearBar;
        if (showFear)
        {
            var bar = hud.fearBar;
            bar.enabled = false;
            if (bar.transform.parent.name == "FearBarBG")
                bar.transform.parent.gameObject.SetActive(false);
        }
        for (int i = 0; i < art.Length; i++) art[i] = MakeSprite(i);
        float height = showFear ? 176 : 116;
        panel = Rect("House progress", original.parent, 24, 24, 308, height);
        panel.SetSiblingIndex(original.GetSiblingIndex());
        Fit();
        Box(panel, "Shadow", 0, 4, 308, height, new Color32(0, 0, 0, 55));
        Box(panel, "Edge", 0, 0, 308, height, new Color32(237, 192, 122, 235));
        Box(panel, "Surface", 1, 1, 306, height - 2, new Color32(24, 65, 62, 242));
        Row(0, "Уборка", 15, new Color32(116, 228, 194, 255));
        Row(1, "Призраки", 65, new Color32(255, 201, 111, 255));
        if (showFear)
        {
            Box(panel, "Divider", 18, 116, 272, 1, new Color32(255,255,255,35));
            Row(2, "Страх", 128, new Color32(255, 127, 139, 255));
        }
        else
        {
            // The fallback canvas has its own fear text.
            var fallback = original.parent.Find("FearText") as RectTransform;
            if (fallback) fallback.anchoredPosition = new Vector2(30, -220);
        }
    }

    void Row(int i, string label, int y, Color accent)
    {
        var row = Rect(label, panel, 16, y, 276, 36);
        var tint = accent;
        tint.a = .13f;
        Box(row, "Badge", 0, 0, 34, 34, tint);
        Box(row, "Symbol", 5, 5, 24, 24, accent, i + 1);
        Text(row, label, 44, 146, new Color32(255,244,216,255), TextAlignmentOptions.MidlineLeft);
        values[i] = Text(row, "0%", 192, 84, accent, TextAlignmentOptions.MidlineRight);
        Box(row, "Track", 44, 28, 232, 6, new Color32(55, 98, 91, 255));
        fills[i] = Box(row, "Fill", 44, 28, 0, 6, accent);
    }

    static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
        return r;
    }

    RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color color, int icon = 0)
    {
        var r = Rect(name, parent, x, y, w, h);
        var image = r.gameObject.AddComponent<Image>();
        image.sprite = art[icon];
        image.type = icon == 0 ? Image.Type.Sliced : Image.Type.Simple;
        image.pixelsPerUnitMultiplier = h <= 6 ? 8 : 2;
        image.color = color;
        image.raycastTarget = false;
        return r;
    }

    TextMeshProUGUI Text(Transform parent, string str, int x, int width, Color color, TextAlignmentOptions align)
    {
        var text = Rect("Label", parent, x, -2, width, 25).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = progressText.font;
        text.fontSize = 18;
        text.fontStyle = FontStyles.Bold;
        text.alignment = align;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.color = color;
        text.text = str;
        return text;
    }

    // Signed distances for the rounded frame, sparkles, ghost and heart.
    static Sprite MakeSprite(int kind)
    {
        const int n = 96;
        var tex = new Texture2D(n,n,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[n*n];
        for (int j=0; j<n; j++)
        for (int i=0; i<n; i++)
        {
            float x=(i+.5f)/4-12, y=(j+.5f)/4-12;
            float a=Mathf.Abs(x), d;
            if (kind==0)
                d=new Vector2(Mathf.Max(0,a-5.75f),Mathf.Max(0,Mathf.Abs(y)-5.75f)).magnitude-6;
            else if (kind==1)
                d=Mathf.Min(Star(x+2,y+1,8.6f),Mathf.Min(Star(x-6,y-6,4),Star(x-6,y+6,2.8f)));
            else if (kind==2)
            {
                d=Mathf.Max(new Vector2(x,Mathf.Max(0,y-1.5f)).magnitude-8,
                    -y-7.7f-1.55f*Mathf.Cos(x*.79f));
                d=Mathf.Max(d,1.55f-new Vector2(a-3,y-2).magnitude);
            }
            else
            {
                float lobe = new Vector2(a-4.3f,y-3).magnitude-5.6f;
                d=Mathf.Min(lobe,Mathf.Max(y, (a-y*.94f-9.1f)*.72f));
            }
            pixels[j*n+i]=new Color(1,1,1,Mathf.Clamp01(.5f-d*4));
        }
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,
            kind==0 ? Vector4.one*25 : Vector4.zero);
    }

    static float Star(float x,float y,float r)
    {
        float a=Mathf.Sqrt(Mathf.Abs(x))+Mathf.Sqrt(Mathf.Abs(y));
        return (a*a-r)*.35f;
    }
}
