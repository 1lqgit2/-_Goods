using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using DG.Tweening;

/// <summary>
/// 应用内条款阅读面板（用户协议 / 隐私政策）。
/// 在抖音小游戏（WebGL）中 Application.OpenURL 会被容器拦截，点了没有反应，
/// 因此这里改为在当前 Canvas 最上层动态生成一个可滚动的全文面板，
/// 不依赖网络与外链，任何平台都能正常查看。
/// </summary>
public class LegalDocView : MonoBehaviour
{
    static LegalDocView current;

    RectTransform panel;
    Text titleText;
    Text bodyText;
    CanvasGroup group;
    float uiScale = 1f;
    Font uiFont;

    // 主题色（与「枕溪静待风来」青玉水墨皮肤一致）
    static readonly Color Cream = new Color(0.976f, 0.980f, 0.945f, 1f);
    static readonly Color Rose = new Color(0.180f, 0.620f, 0.580f, 1f);
    static readonly Color DeepPlum = new Color(0.090f, 0.270f, 0.260f, 1f);
    static readonly Color SoftPink = new Color(0.820f, 0.920f, 0.880f, 1f);
    static readonly Color Dim = new Color(0.050f, 0.160f, 0.160f, 0.78f);

    /// <summary>打开面板。source 用于定位所在 Canvas 与取 UI 字体。</summary>
    public static void Show(string title, string body, Transform source)
    {
        if (current != null)
        {
            current.SetContent(title, body);
            return;
        }

        Canvas canvas = null;
        if (source != null) canvas = source.GetComponentInParent<Canvas>();
        if (canvas == null) canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[LegalDocView] 找不到 Canvas，无法显示条款");
            return;
        }
        canvas = canvas.rootCanvas;

        GameObject go = new GameObject("LegalDocView", typeof(RectTransform));
        LegalDocView view = go.AddComponent<LegalDocView>();
        view.Build(canvas, source, title, body);
        current = view;
    }

    void Build(Canvas canvas, Transform source, string title, string body)
    {
        uiFont = PickFont(source);

        RectTransform self = (RectTransform)transform;
        self.SetParent(canvas.transform, false);
        self.SetAsLastSibling();
        Stretch(self);

        // 宽高参考 1080 宽屏，按当前 Canvas 实际宽度等比缩放
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        float cw = canvasRect != null ? canvasRect.rect.width : 1080f;
        if (cw <= 1f) cw = 1080f;
        uiScale = cw / 1080f;

        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        // 1. 半透明遮罩（同时挡住下层点击）
        Image dim = NewImage("Dim", self, Dim);
        Stretch(dim.rectTransform);

        // 2. 面板
        Image panelBg = NewImage("Panel", self, Cream);
        panel = panelBg.rectTransform;
        panel.anchorMin = new Vector2(0.055f, 0.075f);
        panel.anchorMax = new Vector2(0.945f, 0.915f);
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;
        ApplyRounded(panelBg, 44f * uiScale);

        // 3. 标题
        titleText = NewText("Title", panel, title, Mathf.RoundToInt(52 * uiScale), Rose, TextAnchor.MiddleCenter);
        RectTransform titleRt = titleText.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.offsetMin = new Vector2(140 * uiScale, 0f);
        titleRt.offsetMax = new Vector2(-140 * uiScale, 0f);
        titleRt.sizeDelta = new Vector2(titleRt.sizeDelta.x, 120 * uiScale);
        titleRt.anchoredPosition = new Vector2(0f, -34 * uiScale);
        titleText.fontStyle = FontStyle.Bold;

        // 4. 标题下细分隔线
        Image line = NewImage("TitleLine", panel, SoftPink);
        RectTransform lineRt = line.rectTransform;
        lineRt.anchorMin = new Vector2(0.08f, 1f);
        lineRt.anchorMax = new Vector2(0.92f, 1f);
        lineRt.pivot = new Vector2(0.5f, 1f);
        lineRt.offsetMin = Vector2.zero;
        lineRt.offsetMax = Vector2.zero;
        lineRt.sizeDelta = new Vector2(0f, Mathf.Max(2f, 3f * uiScale));
        lineRt.anchoredPosition = new Vector2(0f, -156 * uiScale);

        // 5. 右上角关闭按钮
        Button closeBtn = NewRoundButton(panel, "×", 82 * uiScale, new Color(0.860f, 0.930f, 0.900f, 1f), DeepPlum, Close);
        RectTransform closeRt = (RectTransform)closeBtn.transform;
        closeRt.anchorMin = new Vector2(1f, 1f);
        closeRt.anchorMax = new Vector2(1f, 1f);
        closeRt.pivot = new Vector2(0.5f, 0.5f);
        closeRt.anchoredPosition = new Vector2(-56 * uiScale, -60 * uiScale);

        // 6. 正文滚动区
        RectTransform area = NewRect("ScrollView", panel);
        area.anchorMin = new Vector2(0f, 0f);
        area.anchorMax = new Vector2(1f, 1f);
        area.offsetMin = new Vector2(56 * uiScale, 196 * uiScale);
        area.offsetMax = new Vector2(-56 * uiScale, -178 * uiScale);

        Image viewportImg = area.gameObject.AddComponent<Image>();
        viewportImg.color = new Color(1f, 1f, 1f, 0f);
        area.gameObject.AddComponent<RectMask2D>();

        RectTransform content = NewRect("Content", area);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = new Vector2(0f, 0f);
        content.offsetMax = new Vector2(0f, 0f);
        content.sizeDelta = new Vector2(0f, 0f);

        bodyText = content.gameObject.AddComponent<Text>();
        bodyText.font = uiFont;
        bodyText.fontSize = Mathf.RoundToInt(31 * uiScale);
        bodyText.lineSpacing = 1.35f;
        bodyText.color = DeepPlum;
        bodyText.alignment = TextAnchor.UpperLeft;
        bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
        bodyText.verticalOverflow = VerticalWrapMode.Overflow;
        bodyText.supportRichText = false;
        bodyText.text = body;

        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = area;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 34f * uiScale;
        scroll.decelerationRate = 0.25f;

        // 7. 底部「我知道了」
        Text hint = NewText("Hint", panel, "上下滑动可查看完整内容", Mathf.RoundToInt(23 * uiScale),
            new Color(0.42f, 0.55f, 0.52f, 1f), TextAnchor.MiddleCenter);
        RectTransform hintRt = hint.rectTransform;
        hintRt.anchorMin = new Vector2(0f, 0f);
        hintRt.anchorMax = new Vector2(1f, 0f);
        hintRt.pivot = new Vector2(0.5f, 0f);
        hintRt.offsetMin = new Vector2(0f, 0f);
        hintRt.offsetMax = new Vector2(0f, 0f);
        hintRt.sizeDelta = new Vector2(0f, 34 * uiScale);
        hintRt.anchoredPosition = new Vector2(0f, 152 * uiScale);

        Button okBtn = NewRoundButton(panel, "我知道了", 0f, Rose, Color.white, Close);
        RectTransform okRt = (RectTransform)okBtn.transform;
        okRt.anchorMin = new Vector2(0.5f, 0f);
        okRt.anchorMax = new Vector2(0.5f, 0f);
        okRt.pivot = new Vector2(0.5f, 0f);
        okRt.sizeDelta = new Vector2(420 * uiScale, 104 * uiScale);
        okRt.anchoredPosition = new Vector2(0f, 34 * uiScale);
        // 高度确定后按半高设圆角，做出胶囊形按钮
        ApplyRounded((Image)okBtn.targetGraphic, okRt.sizeDelta.y * 0.48f);

        // 入场动画
        panel.localScale = Vector3.one * 0.94f;
        group.DOFade(1f, 0.14f).SetUpdate(true);
        panel.DOScale(1f, 0.18f).SetEase(Ease.OutBack).SetUpdate(true);

        // 首帧强制重算一次内容高度，避免初始高度为 0 导致无法滚动
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        scroll.verticalNormalizedPosition = 1f;
    }

    void SetContent(string title, string body)
    {
        if (titleText != null) titleText.text = title;
        if (bodyText != null) bodyText.text = body;

        ScrollRect scroll = GetComponentInChildren<ScrollRect>(true);
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }

    void Close()
    {
        if (AudioManager.instance != null && AudioManager.instance.btnSound != null)
            AudioManager.instance.btnSound.Play();

        current = null;
        transform.DOKill();
        Destroy(gameObject);
    }

#if !UNITY_WEBGL || UNITY_EDITOR
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
    }
#endif

    // ---------------------------------------------------------------- helpers

    static Font PickFont(Transform source)
    {
        if (source != null)
        {
            Text[] texts = source.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
                if (texts[i] != null && texts[i].font != null) return texts[i].font;
        }

        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas != null)
        {
            Text[] texts = canvas.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
                if (texts[i] != null && texts[i].font != null) return texts[i].font;
        }

        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static Image NewImage(string name, Transform parent, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = true;
        return img;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // ------------------------------------------------------------ 圆角/圆形贴图
    // 注意：不能再用 Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd")。
    // 内置 UI 图集（UISprite / Knob）只属于编辑器默认资源，打进包里是取不到的，
    // 运行时会报 "The resource UI/Skin/UISprite.psd could not be loaded"。
    // 这里改为运行时用代码生成贴图，任何平台都可用。

    const int RoundTexSize = 96;   // 圆角贴图边长（像素）
    const int RoundTexRadius = 30; // 圆角贴图自身的圆角半径（像素）

    static Sprite roundSprite;     // 九宫格圆角图，白底 + 透明度
    static Sprite circleSprite;    // 圆形图

    /// <summary>九宫格圆角矩形贴图（白底，靠 Image.color 上色）。</summary>
    static Sprite GetRoundSprite()
    {
        if (roundSprite != null) return roundSprite;

        int n = RoundTexSize;
        int r = RoundTexRadius;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.name = "LegalDoc_Rounded";
        tex.hideFlags = HideFlags.HideAndDontSave;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                // 像素中心到圆角矩形的有符号距离，1px 抗锯齿
                float dx = Mathf.Abs(x + 0.5f - n * 0.5f) - (n * 0.5f - r);
                float dy = Mathf.Abs(y + 0.5f - n * 0.5f) - (n * 0.5f - r);
                float outside = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) +
                                           Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
                float dist = outside + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
                float a = Mathf.Clamp01(0.5f - dist);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);

        roundSprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, n, n),
            new Vector2(0.5f, 0.5f),
            100f,                                  // pixelsPerUnit 与 Canvas 默认 100 一致
            0,
            SpriteMeshType.FullRect,
            new Vector4(r, r, r, r));              // 九宫格边界
        roundSprite.name = "LegalDoc_Rounded";
        roundSprite.hideFlags = HideFlags.HideAndDontSave;
        return roundSprite;
    }

    /// <summary>圆形贴图（白底，靠 Image.color 上色）。</summary>
    static Sprite GetCircleSprite()
    {
        if (circleSprite != null) return circleSprite;

        int n = 128;
        float r = n * 0.5f - 1f;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.name = "LegalDoc_Circle";
        tex.hideFlags = HideFlags.HideAndDontSave;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - n * 0.5f;
                float dy = y + 0.5f - n * 0.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                float a = Mathf.Clamp01(0.5f - dist);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);

        circleSprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, n, n),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
        circleSprite.name = "LegalDoc_Circle";
        circleSprite.hideFlags = HideFlags.HideAndDontSave;
        return circleSprite;
    }

    /// <summary>给 Image 套九宫格圆角。radius 为 Canvas 像素单位下的圆角半径。</summary>
    void ApplyRounded(Image img, float radius)
    {
        if (img == null) return;
        img.sprite = GetRoundSprite();
        img.type = Image.Type.Sliced;
        // 九宫格边界按纹理圆角 30px 计算：multiplier 越小圆角越大
        img.pixelsPerUnitMultiplier = Mathf.Clamp(RoundTexRadius / Mathf.Max(1f, radius), 0.05f, 4f);
    }

    void ApplyCircle(Image img)
    {
        if (img == null) return;
        img.sprite = GetCircleSprite();
        img.type = Image.Type.Simple;
        img.pixelsPerUnitMultiplier = 1f;
    }

    Text NewText(string name, Transform parent, string value, int size, Color color, TextAnchor anchor)
    {
        RectTransform rt = NewRect(name, parent);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = uiFont;
        t.text = value;
        t.fontSize = size;
        t.color = color;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    Button NewRoundButton(Transform parent, string label, float circleSize, Color bg, Color fg, UnityAction onClick)
    {
        Image img = NewImage("Btn_" + label, parent, bg);
        if (circleSize > 0f)
        {
            ApplyCircle(img);
            img.rectTransform.sizeDelta = new Vector2(circleSize, circleSize);
        }
        else
        {
            // 默认胶囊圆角（实际尺寸在调用处确定后会再按半高重设一次）
            ApplyRounded(img, 52f * uiScale);
        }

        Button btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
        cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        cb.selectedColor = Color.white;
        cb.fadeDuration = 0.06f;
        btn.colors = cb;
        btn.onClick.AddListener(onClick);

        int fontSize = circleSize > 0f ? Mathf.RoundToInt(circleSize * 0.66f) : Mathf.RoundToInt(40 * uiScale);
        Text t = NewText("Text", img.rectTransform, label, fontSize, fg, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        t.fontStyle = FontStyle.Bold;
        return btn;
    }
}
