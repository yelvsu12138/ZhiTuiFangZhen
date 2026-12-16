using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI 控制器：HUD 刷新 + 胜利面板。这是课内"UI"知识点。
/// 在 Inspector 里把 Canvas 下的 Text/Panel 拖到对应字段。
/// </summary>
public class UIController : MonoBehaviour
{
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

        RectTransform panelRect = winPanel.GetComponent<RectTransform>();
        float h = panelRect != null && panelRect.rect.height > 0f ? panelRect.rect.height : 300f;
        float w = panelRect != null && panelRect.rect.width > 0f ? panelRect.rect.width : 400f;

        Place(winText, 0f, h * 0.28f, w * 0.95f, 60f);
        Place(starText, 0f, 0f, w * 0.5f, 70f);
        Place(nextText, 0f, -h * 0.28f, w * 0.95f, 50f);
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
        => stepText.text = "步数：" + steps;

    public void SetLevel(int current, int total)
        => levelText.text = "关卡 " + current + " / " + total;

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
        starText.text = new string('★', stars) + new string('☆', 3 - stars);
    }

    public void HideWin()
        => winPanel.SetActive(false);

    /// <summary>
    /// 全部关卡通关后的总结画面：复用同一个 winPanel，只替换三行文案。
    /// 不新增场景物体，避免额外引用和层级问题。
    /// </summary>
    public void ShowFinalWin(int totalStars, int levelCount)
    {
        winPanel.SetActive(true);
        AutoLayoutWinPanel();              // 先激活再摆位（隐藏时 RectTransform 尺寸无效）
        winText.text = "恭喜通关！全部 " + levelCount + " 关完成";
        starText.text = "总计 " + totalStars + " / " + (levelCount * 3) + " 星";
        // 复用"按空格"那一行：通关态下改成返回菜单提示
        Text[] all = FindObjectsOfType<Text>(true);
        foreach (Text t in all)
        {
            if (t == null) continue;
            string n = t.gameObject.name;
            string c = t.text == null ? "" : t.text;
            if (t.transform.parent == winPanel.transform &&
                (n.Contains("空格") || c.Contains("空格")))
            {
                t.text = "按 空格 返回主菜单";
                break;
            }
        }
    }
}
