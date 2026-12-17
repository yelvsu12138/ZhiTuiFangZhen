using UnityEngine;

/// <summary>
/// 箱子的显示层：只负责自己的外观。位置由 GameManager 同步，
/// 归位时在"原木箱 / 翠绿宝石箱"两张像素贴图间切换。
/// </summary>
public class Box : MonoBehaviour
{
    public Vector2Int GridPos { get; set; }

    private SpriteRenderer sr;
    private Vector3 baseScale;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
        // 像素贴图自带颜色，着色器染色必须重置为白，否则整体偏暗偏色
        if (sr != null)
            sr.color = Color.white;
    }

    public void SetOnGoal(bool onGoal)
    {
        if (sr == null) return;
        sr.sprite = onGoal ? PixelArt.BoxOnGoal : PixelArt.Box;
        sr.color = Color.white;
    }

    /// <summary>归位特效：先放大再弹回原尺寸，配合短暂高亮闪光。</summary>
    public System.Collections.IEnumerator Pop()
    {
        if (sr == null) yield break;

        const float dur = 0.18f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            float scale = 1f + 0.25f * Mathf.Sin(k * Mathf.PI);  // 1 → 1.25 → 1
            transform.localScale = baseScale * scale;
            sr.color = Color.Lerp(new Color(1.6f, 1.6f, 1.6f, 1f), Color.white, k);
            yield return null;
        }
        transform.localScale = baseScale;
        sr.color = Color.white;
    }
}
