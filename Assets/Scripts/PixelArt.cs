using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 像素美术工厂：运行时程序化生成 16x16 像素贴图，不依赖任何外部图片资源。
/// 所有纹理使用 Point 过滤 + Clamp 环绕，保持硬边像素感。
/// pixelsPerUnit = 16，使一张 16x16 贴图正好铺满一个 cellSize=1 的格子。
/// </summary>
public static class PixelArt
{
    public const int Size = 16;
    public const float PPU = 16f;

    // ---------- 复古像素调色板（有限色板更有像素味） ----------
    public static readonly Color32 CLEAR   = new Color32(0, 0, 0, 0);
    public static readonly Color32 INK     = new Color32(26, 28, 44, 255);   // 砖缝 / 描边
    public static readonly Color32 STONE_D = new Color32(58, 64, 98, 255);
    public static readonly Color32 STONE   = new Color32(86, 96, 140, 255);
    public static readonly Color32 STONE_L = new Color32(126, 140, 194, 255);
    public static readonly Color32 FLOOR_A = new Color32(74, 81, 115, 255);
    public static readonly Color32 FLOOR_B = new Color32(60, 67, 96, 255);
    public static readonly Color32 FLOOR_E = new Color32(44, 49, 72, 255);
    public static readonly Color32 GOLD_D  = new Color32(150, 100, 20, 255);
    public static readonly Color32 GOLD    = new Color32(255, 208, 56, 255);
    public static readonly Color32 GOLD_L  = new Color32(255, 240, 160, 255);
    public static readonly Color32 WOOD_D  = new Color32(104, 51, 18, 255);
    public static readonly Color32 WOOD    = new Color32(181, 101, 29, 255);
    public static readonly Color32 WOOD_L  = new Color32(222, 145, 62, 255);
    public static readonly Color32 RIVET   = new Color32(245, 200, 110, 255);
    public static readonly Color32 GEM_D   = new Color32(22, 104, 68, 255);
    public static readonly Color32 GEM     = new Color32(46, 168, 108, 255);
    public static readonly Color32 GEM_L   = new Color32(96, 220, 150, 255);
    public static readonly Color32 SKIN    = new Color32(244, 204, 164, 255);
    public static readonly Color32 HAIR    = new Color32(52, 42, 38, 255);
    public static readonly Color32 BLUE_D  = new Color32(36, 66, 122, 255);
    public static readonly Color32 BLUE    = new Color32(72, 142, 214, 255);
    public static readonly Color32 BLUE_L  = new Color32(124, 184, 236, 255);
    public static readonly Color32 BLACK   = new Color32(20, 22, 36, 255);

    // ---------- 缓存 ----------
    private static Sprite sWall, sFloor, sGoal, sBox, sBoxOn, sPlayer, sPlayerStep, sFrame;

    public static Sprite Wall       { get { if (sWall       == null) sWall       = BuildWall();        return sWall; } }
    public static Sprite Floor      { get { if (sFloor      == null) sFloor      = BuildFloor();       return sFloor; } }
    public static Sprite Goal       { get { if (sGoal       == null) sGoal       = BuildGoal();        return sGoal; } }
    public static Sprite Box        { get { if (sBox        == null) sBox        = BuildBox(false);    return sBox; } }
    public static Sprite BoxOnGoal  { get { if (sBoxOn      == null) sBoxOn      = BuildBox(true);     return sBoxOn; } }
    public static Sprite Player     { get { if (sPlayer     == null) sPlayer     = BuildPlayer(false); return sPlayer; } }
    public static Sprite PlayerStep { get { if (sPlayerStep == null) sPlayerStep = BuildPlayer(true);  return sPlayerStep; } }
    /// <summary>像素风九宫格边框（用于面板/按钮底），border=6 支持 Sliced 拉伸不变形。</summary>
    public static Sprite Frame     { get { if (sFrame  == null) sFrame  = BuildFrame();     return sFrame; } }

    // ---------- 像素画布 ----------
    private sealed class Pix
    {
        private readonly Color32[] p = new Color32[Size * Size];
        public Pix(Color32 fill) { for (int i = 0; i < p.Length; i++) p[i] = fill; }
        public void Set(int x, int y, Color32 c)
        {
            if (x >= 0 && x < Size && y >= 0 && y < Size) p[y * Size + x] = c;
        }
        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++) Set(i, j, c);
        }
        public Sprite ToSprite(string name, Vector4 border = default)
        {
            Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.anisoLevel = 0;
            tex.SetPixels32(p);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), PPU, 0, SpriteMeshType.FullRect, border);
        }
    }

    // ---------- 砖墙 ----------
    private static Sprite BuildWall()
    {
        Pix c = new Pix(INK);
        Brick(c, 1, 1, 7, 6);
        Brick(c, 8, 1, 7, 6);
        Brick(c, -3, 8, 7, 6);
        Brick(c, 4, 8, 7, 6);
        Brick(c, 11, 8, 7, 6);
        return c.ToSprite("PX_Wall");
    }
    private static void Brick(Pix c, int x, int y, int w, int h)
    {
        c.Rect(x, y, w, h, STONE);
        c.Rect(x, y + h - 1, w, 1, STONE_L);   // 顶部高光
        c.Rect(x, y, w, 1, STONE_D);           // 底部阴影
        c.Rect(x + w - 1, y, 1, h, INK);       // 右侧砖缝
    }

    // ---------- 地砖 ----------
    private static Sprite BuildFloor()
    {
        Pix c = new Pix(FLOOR_E);
        c.Rect(1, 1, 14, 14, FLOOR_A);
        c.Rect(1, 8, 7, 7, FLOOR_B);
        c.Rect(8, 1, 7, 7, FLOOR_B);
        c.Set(1, 14, FLOOR_A); c.Set(2, 14, FLOOR_A);
        c.Rect(1, 14, 14, 1, FLOOR_A);
        return c.ToSprite("PX_Floor");
    }

    // ---------- 目标宝石 ----------
    private static Sprite BuildGoal()
    {
        Pix c = new Pix(CLEAR);
        // 菱形：中心在 (7.5, 7.5)
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                float d = Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f);
                if (d <= 6.6f)
                    c.Set(x, y, d >= 5.2f ? GOLD_D : GOLD);
            }
        }
        // 高光与十字闪光
        c.Rect(6, 9, 2, 2, GOLD_L);
        c.Set(7, 12, GOLD_L); c.Set(8, 3, GOLD_L);
        c.Set(3, 7, GOLD_L); c.Set(12, 8, GOLD_L);
        c.Set(7, 7, WHITE32());
        return c.ToSprite("PX_Goal");
    }
    private static Color32 WHITE32() { return new Color32(255, 255, 240, 255); }

    // ---------- 木箱（归位时变翠绿宝石箱） ----------
    private static Sprite BuildBox(bool onGoal)
    {
        Color32 edge = onGoal ? GEM_D  : WOOD_D;
        Color32 body = onGoal ? GEM   : WOOD;
        Color32 lite = onGoal ? GEM_L : WOOD_L;
        Color32 riv  = onGoal ? GOLD_L: RIVET;

        Pix c = new Pix(edge);
        c.Rect(1, 1, 14, 14, body);
        c.Rect(1, 13, 14, 2, lite);          // 顶高光
        c.Rect(1, 1, 14, 1, edge);
        // 十字加固木条 + 阴影
        c.Rect(7, 1, 2, 14, lite);
        c.Rect(9, 1, 1, 14, body);
        c.Rect(1, 7, 14, 2, lite);
        c.Rect(1, 5, 14, 1, body);
        // 四角铆钉
        c.Set(2, 2, riv); c.Set(13, 2, riv);
        c.Set(2, 13, riv); c.Set(13, 13, riv);
        c.Set(7, 7, riv); c.Set(8, 8, riv);
        return c.ToSprite(onGoal ? "PX_BoxOnGoal" : "PX_Box");
    }

    // ---------- 玩家：像素小冒险家（step=true 为迈步帧，腿部交替） ----------
    private static Sprite BuildPlayer(bool step)
    {
        Pix c = new Pix(CLEAR);
        // 影子
        c.Rect(4, 0, 8, 1, new Color32(0, 0, 0, 90));
        // 帽子
        c.Rect(4, 12, 8, 1, HAIR);
        c.Rect(5, 13, 6, 2, HAIR);
        // 脸
        c.Rect(5, 8, 6, 4, SKIN);
        c.Set(6, 10, BLACK); c.Set(9, 10, BLACK);   // 眼睛
        // 身体
        c.Rect(4, 4, 8, 4, BLUE);
        c.Rect(4, 7, 8, 1, BLUE_L);
        c.Rect(4, 4, 8, 1, BLUE_D);
        // 手臂（迈步帧前后摆动）
        if (step)
        {
            c.Rect(2, 5, 2, 3, BLUE); c.Rect(2, 5, 2, 1, SKIN);
            c.Rect(12, 3, 2, 3, BLUE); c.Rect(12, 5, 2, 1, SKIN);
        }
        else
        {
            c.Rect(2, 4, 2, 4, BLUE); c.Rect(2, 4, 2, 1, SKIN);
            c.Rect(12, 4, 2, 4, BLUE); c.Rect(12, 4, 2, 1, SKIN);
        }
        // 脚：两帧左右腿交替抬起
        if (step)
        {
            c.Rect(3, 3, 3, 2, HAIR);
            c.Rect(10, 1, 3, 2, HAIR);
        }
        else
        {
            c.Rect(4, 2, 3, 2, HAIR);
            c.Rect(9, 2, 3, 2, HAIR);
        }
        return c.ToSprite(step ? "PX_PlayerStep" : "PX_Player");
    }

    // ---------- 像素边框九宫格 ----------
    private static Sprite BuildFrame()
    {
        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.name = "PX_Frame";
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.anisoLevel = 0;
        Color32[] p = new Color32[Size * Size];
        for (int i = 0; i < p.Length; i++) p[i] = CLEAR;
        FillRect(p, 0, 0, Size, Size, INK);          // 外描边
        FillRect(p, 1, 1, Size - 2, Size - 2, STONE_D); // 内底
        FillRect(p, 2, 2, Size - 4, Size - 4, FLOOR_E); // 面板内容底
        // 内层亮线
        FillRect(p, 1, 1, Size - 2, 1, STONE_L);
        FillRect(p, 1, 1, 1, Size - 2, STONE_L);
        // 四角装饰点
        SetP(p, 0, 0, GOLD); SetP(p, Size - 1, 0, GOLD);
        SetP(p, 0, Size - 1, GOLD); SetP(p, Size - 1, Size - 1, GOLD);
        tex.SetPixels32(p);
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), PPU, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
    }
    private static void FillRect(Color32[] p, int x, int y, int w, int h, Color32 c)
    {
        for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++)
                if (i >= 0 && i < Size && j >= 0 && j < Size) p[j * Size + i] = c;
    }
    private static void SetP(Color32[] p, int x, int y, Color32 c)
    {
        if (x >= 0 && x < Size && y >= 0 && y < Size) p[y * Size + x] = c;
    }

    // ---------- 工具：把像素皮肤套到物体上 ----------
    /// <summary>给物体（含子节点）所有 SpriteRenderer 设置像素贴图，并把染色重置为白色避免二次着色。</summary>
    public static void Apply(GameObject go, Sprite sprite)
    {
        if (go == null) return;
        SpriteRenderer[] srs = go.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (SpriteRenderer sr in srs)
        {
            sr.sprite = sprite;
            sr.color = Color.white;
        }
    }

    /// <summary>给 UI 文字加硬边描边，模拟街机像素字体效果。</summary>
    public static void PixelOutline(Text t, Color color, Vector2 distance)
    {
        if (t == null) return;
        Outline o = t.GetComponent<Outline>();
        if (o == null) o = t.gameObject.AddComponent<Outline>();
        o.effectColor = color;
        o.effectDistance = distance;
        o.useGraphicAlpha = true;
    }

    /// <summary>把 Image 变成像素九宫格边框面板（Sliced 不会拉伸变形）。</summary>
    public static void ApplyFrame(Image img)
    {
        if (img == null) return;
        img.sprite = Frame;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
    }
}
