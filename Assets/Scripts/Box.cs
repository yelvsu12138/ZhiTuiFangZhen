using UnityEngine;

/// <summary>
/// 箱子的显示层：只负责自己的外观（位置由 GameManager 同步，颜色随"是否归位"变化）。
/// </summary>
public class Box : MonoBehaviour
{
    public Vector2Int GridPos { get; set; }

    private SpriteRenderer sr;

    [SerializeField] private Color colorNormal = new Color(0.85f, 0.55f, 0.25f); // 未归位：棕
    [SerializeField] private Color colorOnGoal = new Color(0.30f, 0.80f, 0.45f); // 归位：绿

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    public void SetOnGoal(bool onGoal)
    {
        if (sr != null)
            sr.color = onGoal ? colorOnGoal : colorNormal;
    }
}
