using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 主菜单 / 选关：纯代码构建 UI，像素风外观。
/// </summary>
public class MenuManager : MonoBehaviour
{
    // 像素风配色（有限色板）
    private static readonly Color Cyan   = new Color32(96, 200, 216, 255);   // 主色：青
    private static readonly Color Gold   = new Color32(255, 214, 92, 255);   // 强调：金
    private static readonly Color Cream  = new Color32(244, 236, 214, 255);  // 正文：奶油
    private static readonly Color Muted  = new Color32(150, 158, 186, 255);  // 次要：灰蓝
    private static readonly Color Locked = new Color32(92, 96, 120, 255);    // 锁定：暗灰
    private static readonly Color Ink    = new Color32(20, 22, 36, 255);     // 描边：近黑

    public int TotalLevels = 4;

    private void Start()
    {
        // 像素风背景色
        if (Camera.main != null)
            Camera.main.backgroundColor = new Color(0.08f, 0.09f, 0.15f, 1f);

        Font font = GetFont();
        GameObject canvasGo = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960, 540);

        if (UnityEngine.EventSystems.EventSystem.current == null)
            new GameObject("EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.EventSystems.StandaloneInputModule));

        SaveData data = SaveManager.Load() ?? new SaveData();
        int unlocked = Mathf.Clamp(data.unlockedLevel, 1, TotalLevels);

        // ---------- 顶部装饰条 ----------
        CreatePixelRect(canvas.transform, "DecoTop", new Vector2(0, 232), new Vector2(960, 8), Cyan);
        CreatePixelRect(canvas.transform, "DecoBottom", new Vector2(0, -232), new Vector2(960, 8), Cyan);

        // ---------- 标题（描边 + 硬阴影 = 街机像素字） ----------
        Text title = CreateText(canvas.transform, "智推方阵", font, 64, new Vector2(0, 176), Gold, true);
        AddShadow(title, new Vector2(4, -4));
        CreateText(canvas.transform, "推箱入位 · 步步为营", font, 22, new Vector2(0, 116), Muted, false);

        // ---------- 关卡按钮 ----------
        for (int i = 1; i <= TotalLevels; i++)
        {
            bool open = i <= unlocked;
            string stars = "";
            if (open && data.stars != null && data.stars.Length >= i)
                stars = "\n" + new string('★', data.stars[i - 1]) + new string('☆', 3 - data.stars[i - 1]);

            string label = open ? "第 " + i + " 关" + stars : "锁定";

            CreateButton(canvas.transform, font, label,
                new Vector2((i - (TotalLevels + 1) / 2.0f) * 190f, -8f),
                new Vector2(150, 120), open, i);

            if (open && data.bestSteps != null && data.bestSteps.Length >= i && data.bestSteps[i - 1] > 0)
                CreateText(canvas.transform, "最少 " + data.bestSteps[i - 1] + " 步", font, 17,
                    new Vector2((i - (TotalLevels + 1) / 2.0f) * 190f, -92f), Muted, false);
        }

        // ---------- 操作说明 ----------
        CreateText(canvas.transform,
            "WASD / 方向键移动   Z 撤销   R 重开   H 提示   ESC 菜单", font, 19,
            new Vector2(0, -168), Cream, false);
    }

    private void OpenLevel(int index)
    {
        MenuManager.SelectedLevel = index;
        UnityEngine.SceneManagement.SceneManager.LoadScene("Game");
    }

    /// <summary>选中的关卡号，Game 场景的 GameManager.Start() 会读取它</summary>
    public static int SelectedLevel = 1;

    // ---------- UI 工具 ----------

    private Font GetFont()
    {
        // Unity 2022+ 用 LegacyRuntime.ttf，旧版本用 Arial.ttf
        Font f;
        try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        catch { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
        return f;
    }

    private Image CreatePixelRect(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        RectTransform rt = img.rectTransform;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return img;
    }

    private Text CreateText(Transform parent, string content, Font font, int size,
        Vector2 pos, Color color, bool outline)
    {
        GameObject go = new GameObject("Text_" + content, typeof(Text));
        go.transform.SetParent(parent, false);
        Text t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = content;
        RectTransform rt = t.rectTransform;
        rt.sizeDelta = new Vector2(700, 90);
        rt.anchoredPosition = pos;
        if (outline)
            PixelArt.PixelOutline(t, Ink, new Vector2(3f, -3f));
        return t;
    }

    private void AddShadow(Text t, Vector2 distance)
    {
        Shadow s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.85f);
        s.effectDistance = distance;
        s.useGraphicAlpha = true;
    }

    private Button CreateButton(Transform parent, Font font, string label, Vector2 pos,
        Vector2 size, bool interactable, int levelIndex)
    {
        GameObject go = new GameObject("Btn_Level" + levelIndex, typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        Image img = go.GetComponent<Image>();
        PixelArt.ApplyFrame(img); // 像素九宫格边框
        img.color = interactable ? Color.white : new Color(0.6f, 0.62f, 0.72f, 1f);

        Button btn = go.GetComponent<Button>();
        btn.interactable = interactable;
        if (interactable)
            btn.onClick.AddListener(() => OpenLevel(levelIndex));

        // 悬停 / 按下时的颜色反馈（像素风：青 → 金）
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.85f, 1f, 1f, 1f);
        cb.pressedColor = new Color(0.7f, 0.95f, 1f, 1f);
        cb.disabledColor = new Color(0.6f, 0.62f, 0.72f, 1f);
        cb.colorMultiplier = 1f;
        btn.colors = cb;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        GameObject textGo = new GameObject("Label", typeof(Text));
        textGo.transform.SetParent(go.transform, false);
        Text t = textGo.GetComponent<Text>();
        t.font = font;
        t.fontSize = 24;
        t.color = interactable ? Cream : Locked;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = label;
        t.rectTransform.sizeDelta = size;
        PixelArt.PixelOutline(t, Ink, new Vector2(2f, -2f));

        return btn;
    }
}
