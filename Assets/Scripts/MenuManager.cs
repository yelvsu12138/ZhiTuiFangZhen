using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 开始菜单场景的总控：纯代码生成 UI（标题 + 关卡按钮），不需要在编辑器里手动拼界面。
/// 挂在 Menu 场景的空物体上即可。按存档的解锁进度显示可点/锁定关卡。
/// </summary>
public class MenuManager : MonoBehaviour
{
    public const int TotalLevels = 4;

    /// <summary>选中的关卡号，Game 场景的 GameManager.Start() 会读取它</summary>
    public static int SelectedLevel = 1;

    private void Start()
    {
        if (Camera.main != null)
            Camera.main.backgroundColor = new Color(0.13f, 0.16f, 0.20f);   // 深蓝灰底

        // ---------- Canvas ----------
        GameObject canvasGo = new GameObject("Canvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960, 540);

        // ---------- EventSystem（按钮点击必需，场景里没有就自动建） ----------
        if (UnityEngine.EventSystems.EventSystem.current == null)
            new GameObject("EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.EventSystems.StandaloneInputModule));

        // ---------- 存档：解锁进度与星数 ----------
        SaveData data = SaveManager.Load() ?? new SaveData();
        int unlocked = Mathf.Clamp(data.unlockedLevel, 1, TotalLevels);

        // ---------- 标题 ----------
        CreateText(canvas.transform, "智推方阵", 72, new Vector2(0, 190), Color.white);
        CreateText(canvas.transform, "推箱入位 · 步步为营", 26, new Vector2(0, 110),
            new Color(0.7f, 0.75f, 0.8f));

        // ---------- 关卡按钮 ----------
        for (int i = 1; i <= TotalLevels; i++)
        {
            bool open = i <= unlocked;
            string stars = "";
            if (open && data.stars != null && data.stars.Length >= i)
                stars = "\n" + new string('★', data.stars[i - 1]) + new string('☆', 3 - data.stars[i - 1]);

            string label = open ? "第 " + i + " 关" + stars : "锁定";

            CreateButton(canvas.transform, label,
                new Vector2((i - (TotalLevels + 1) / 2.0f) * 190f, -10f),
                new Vector2(150, 110), open, i);

            if (open && data.bestSteps != null && data.bestSteps.Length >= i && data.bestSteps[i - 1] > 0)
                CreateText(canvas.transform, "最少 " + data.bestSteps[i - 1] + " 步", 18,
                    new Vector2((i - (TotalLevels + 1) / 2.0f) * 190f, -85f),
                    new Color(0.7f, 0.75f, 0.8f));
        }

        // ---------- 操作说明 ----------
        // 原来放在 y=-200 太贴近屏幕底边会被裁掉，上移到 -150 保证完整可见
        CreateText(canvas.transform,
            "WASD / 方向键移动    Z 撤销    R 重开    H 提示", 20,
            new Vector2(0, -150), new Color(0.7f, 0.75f, 0.8f));
    }

    private void OpenLevel(int index)
    {
        SelectedLevel = index;
        SceneManager.LoadScene("Game");
    }

    // ---------- UI 工具 ----------

    private Font GetFont()
    {
        // Unity 2022+ 用 LegacyRuntime.ttf，旧版本用 Arial.ttf
        Font f;
        try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        catch { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
        return f;
    }

    private Text CreateText(Transform parent, string content, int size, Vector2 pos, Color color)
    {
        GameObject go = new GameObject("Text_" + content, typeof(Text));
        go.transform.SetParent(parent, false);
        Text t = go.GetComponent<Text>();
        t.font = GetFont();
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = content;
        RectTransform rt = t.rectTransform;
        rt.sizeDelta = new Vector2(500, 80);
        rt.anchoredPosition = pos;
        return t;
    }

    private Button CreateButton(Transform parent, string label, Vector2 pos,
        Vector2 size, bool interactable, int levelIndex)
    {
        GameObject go = new GameObject("Btn_Level" + levelIndex,
            typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        Image img = go.GetComponent<Image>();
        img.color = interactable ? new Color(0.25f, 0.45f, 0.75f) : new Color(0.25f, 0.25f, 0.28f);

        Button btn = go.GetComponent<Button>();
        btn.interactable = interactable;
        if (interactable)
            btn.onClick.AddListener(() => OpenLevel(levelIndex));

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        GameObject textGo = new GameObject("Label", typeof(Text));
        textGo.transform.SetParent(go.transform, false);
        Text t = textGo.GetComponent<Text>();
        t.font = GetFont();
        t.fontSize = 26;
        t.color = interactable ? Color.white : new Color(0.55f, 0.55f, 0.55f);
        t.alignment = TextAnchor.MiddleCenter;
        t.text = label;
        t.rectTransform.sizeDelta = size;

        return btn;
    }
}
