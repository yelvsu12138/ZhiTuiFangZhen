using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI 控制器：HUD 刷新 + 胜利面板。像素风描边/边框在此统一处理。
/// 在 Inspector 里把 Canvas 下的 Text/Panel 拖到对应字段。
/// </summary>
public class UIController : MonoBehaviour
{
    // 像素风文字色（暖奶油黄）与描边色（近黑）
    private static readonly Color InkColor = new Color32(20, 22, 36, 255);

    private void Start()
    {
        ApplyPixelLook();
        BuildActionBar();
    }

    /// <summary>在 Canvas 底部生成一排像素风可点击按钮（键盘操作仍保留）。</summary>
    private void BuildActionBar()
    {
        // UI 物体并不在 Canvas 层级下，直接全场查找 Canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[UIController] 场景里找不到 Canvas，跳过操作栏");
            return;
        }

        Font font = null;
        try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        catch { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); }

        // 按钮定义：文字 → GameManager 上的方法
        string[] labels = { "撤销 Z", "重开 R", "提示 H", "音乐", "菜单 ESC" };
        UnityEngine.Events.UnityAction[] actions = {
            () => { if (GameManager.Instance != null) GameManager.Instance.DoUndo(); },
            () => { if (GameManager.Instance != null) GameManager.Instance.RestartLevel(); },
            () => { if (GameManager.Instance != null) GameManager.Instance.DoHint(); },
            () => { if (GameManager.Instance != null) GameManager.Instance.ToggleAudio(); },
            () => { if (GameManager.Instance != null) GameManager.Instance.BackToMenu(); }
        };

        float startX = -(labels.Length - 1) * 62f;   // 居中排布，间距 124
        for (int i = 0; i < labels.Length; i++)
        {
            // y 用「距屏幕底部的距离」而非绝对坐标：
            // Canvas 按宽度匹配(800x600)，宽屏下逻辑高度会缩到 ~360，
            // 固定 y=-232 会跑到屏幕外，贴底锚点则任何比例都可见。
            CreateButton(canvas.transform, labels[i], font,
                new Vector2(startX + i * 124f, 26f), new Vector2(112, 34), actions[i]);
        }
    }

    private void CreateButton(Transform parent, string label, Font font, Vector2 pos,
        Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject("ActionBtn_" + label, typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        Image img = go.GetComponent<Image>();
        PixelArt.ApplyFrame(img);
        RectTransform rt = img.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0f);   // 锚在底边中央
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        Button btn = go.GetComponent<Button>();
        btn.onClick.AddListener(onClick);
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.85f, 1f, 1f, 1f);
        cb.pressedColor = new Color(0.7f, 0.95f, 1f, 1f);
        cb.colorMultiplier = 1f;
        btn.colors = cb;

        GameObject textGo = new GameObject("Label", typeof(Text));
        textGo.transform.SetParent(go.transform, false);
        Text t = textGo.GetComponent<Text>();
        t.font = font;
        t.fontSize = 16;
        t.color = new Color32(255, 226, 130, 255);
        t.alignment = TextAnchor.MiddleCenter;
        t.text = label;
        t.rectTransform.sizeDelta = size;
        PixelArt.PixelOutline(t, InkColor, new Vector2(2f, -2f));
    }

    /// <summary>给场景内所有 Text 加硬描边并统一像素配色。</summary>
    private void ApplyPixelLook()
    {
        Text[] all = FindObjectsOfType<Text>(true);
        foreach (Text t in all)
        {
            if (t == null) continue;
            // 保留原本就是深色的文字（如面板底字），只给亮色文字描边
            PixelArt.PixelOutline(t, InkColor, new Vector2(2f, -2f));
            if (t.color.r > 0.6f && t.color.g > 0.6f)
                t.color = new Color32(255, 226, 130, 255);
        }

        if (winPanel != null)
        {
            Image img = winPanel.GetComponent<Image>();
            if (img != null)
            {
                PixelArt.ApplyFrame(img);
                img.color = new Color(1f, 1f, 1f, 0.94f); // 半透明保留一点场景可见
            }
        }
    }

    /// <summary>
    /// 运行时自动把胜利面板三行文字摆正。
    /// 不在 Inspector 里手调锚点，避免文字跑到面板外或被裁切。
    /// </summary>
    private void AutoLayoutWinPanel()
    {
        if (winPanel == null)
        {
            Debug.LogWarning("[UIController] winPanel 引用为空，跳过布局");
            return;
        }

        // 不依赖 Inspector 引用，直接按名字/内容在场景里找三个文字
        Text[] all = FindObjectsOfType<Text>(true);
        Debug.Log("[UIController] 场景里 Text 总数 = " + all.Length);

        Text winText = null;
        Text starText = null;
        Text nextText = null;
        foreach (Text t in all)
        {
            if (t == null) continue;
            string n = t.gameObject.name;
            string c = t.text == null ? "" : t.text;
            if (n.Contains("WinText") || c.Contains("过关")) winText = t;
            else if (n.Contains("StarText") || c.Contains("★") || c.Contains("☆")) starText = t;
            else if (n.Contains("空格") || c.Contains("空格")) nextText = t;
        }

        Debug.Log("[UIController] 找到 win=" + (winText != null) +
                  " star=" + (starText != null) + " next=" + (nextText != null));

        // 找到后才回填序列化字段（找不到时保留 Inspector 里原有的引用）
        if (winText != null) this.winText = winText;
        if (starText != null) this.starText = starText;

        RectTransform panelRect = winPanel.GetComponent<RectTransform>();
        float h = panelRect != null && panelRect.rect.height > 0f ? panelRect.rect.height : 300f;
        float w = panelRect != null && panelRect.rect.width > 0f ? panelRect.rect.width : 400f;

        Place(winText, 0f, h * 0.28f, w * 0.95f, 60f);
        Place(starText, 0f, 0f, w * 0.5f, 70f);
        Place(nextText, 0f, -h * 0.28f, w * 0.95f, 50f);

        // 新摆放的文字重新描边
        if (winText != null) PixelArt.PixelOutline(winText, InkColor, new Vector2(2f, -2f));
        if (starText != null) PixelArt.PixelOutline(starText, InkColor, new Vector2(2f, -2f));
        if (nextText != null) PixelArt.PixelOutline(nextText, InkColor, new Vector2(2f, -2f));
    }

    private void Place(Text t, float x, float y, float width, float height)
    {
        if (t == null) return;
        t.transform.SetParent(winPanel.transform, false);
        RectTransform rt = t.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(width, height);
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
    }

    [Header("游戏内 HUD")]
    [SerializeField] private Text stepText;    // 步数显示
    [SerializeField] private Text levelText;   // 关卡显示
    [SerializeField] private Text hintText;    // H 键提示行（可选：没接也能跑，只是看不到提示）

    [Header("胜利面板")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private Text winText;     // "过关！用了 X 步（最优 Y 步）"
    [SerializeField] private Text starText;    // ★★★

    public void SetSteps(int steps)
        => stepText.text = "步数: " + steps;

    public void SetLevel(int current, int total)
        => levelText.text = "[关卡 " + current + " / " + total + "]";

    public void SetHint(string message)
    {
        if (hintText == null) return;
        hintText.text = message;
        // 提示行可能被裁切：加宽并关闭溢出裁切，保证整句可见
        RectTransform rt = hintText.rectTransform;
        rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 640f), rt.sizeDelta.y);
        hintText.horizontalOverflow = HorizontalWrapMode.Overflow;
        hintText.verticalOverflow = VerticalWrapMode.Overflow;
    }

    public void ClearHint()
    {
        if (hintText != null) hintText.text = "";
    }

    public void ShowWin(int steps, int par, int stars)
    {
        winPanel.SetActive(true);          // 先激活，隐藏状态下设 RectTransform 不生效
        AutoLayoutWinPanel();              // 面板显示的瞬间再摆位
        winText.text = "过关！用了 " + steps + " 步（最优 " + par + " 步）";
        if (starText != null)
            starText.text = new string('★', stars) + new string('☆', 3 - stars);
    }

    public void ShowFinalWin(int total, int levelCount)
    {
        winPanel.SetActive(true);
        AutoLayoutWinPanel();
        winText.text = "全部通关！共 " + total + " / " + (levelCount * 3) + " 星";
    }

    public void HideWin()
        => winPanel.SetActive(false);
}
