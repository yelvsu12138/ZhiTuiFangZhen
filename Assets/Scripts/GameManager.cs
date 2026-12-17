using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 总控：加载关卡、生成视觉物体、处理输入、协调规则层与表现层。
/// 挂在空 GameObject 上（同物体再挂 AudioManager，自动带 AudioSource）。
/// 操作：WASD/方向键移动  Z 撤销  R 重开  H 提示  过关后空格进下一关  Esc 返回菜单
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("关卡设置")]
    public int levelCount = 4;
    [Tooltip("每关最优步数（手动测得；二期换成 BFS 自动计算）")]
    public int[] parSteps = { 1, 5, 5, 8 };

    [Header("预制体")]
    public GameObject wallPrefab;
    public GameObject floorPrefab;
    public GameObject goalPrefab;
    public GameObject boxPrefab;
    public GameObject playerPrefab;

    [Header("网格布局")]
    public float cellSize = 1f;
    public Vector2 origin = new Vector2(-3.5f, -2.5f);

    [Header("组件引用")]
    public UIController ui;
    public AudioManager audioMgr;

    // ---------- 运行时状态 ----------
    private GameGrid grid;                                        // 规则层（纯逻辑）
    private readonly UndoManager undo = new UndoManager();        // 撤销栈
    private Transform levelRoot;                                  // 当前关卡所有物体的父节点
    private Transform playerTf;
    private readonly Dictionary<Vector2Int, Box> boxMap = new Dictionary<Vector2Int, Box>();
    private int currentLevel = 1;
    private int currentOptimal = -1;   // 本关 BFS 最优步数（LoadLevel 时算好，星级用它）
    private bool isMoving;      // 动画播放中锁输入，防连按穿模
    private bool levelWon;

    private static readonly Vector2Int DirUp = new Vector2Int(0, 1);
    private static readonly Vector2Int DirDown = new Vector2Int(0, -1);
    private static readonly Vector2Int DirLeft = new Vector2Int(-1, 0);
    private static readonly Vector2Int DirRight = new Vector2Int(1, 0);

    private void Awake()
    {
        Instance = this;
        levelRoot = new GameObject("LevelRoot").transform;

        // 像素风：正交相机使用低饱和深蓝紫底，突出有限色板的贴图
        if (Camera.main != null)
            Camera.main.backgroundColor = new Color(0.10f, 0.11f, 0.18f, 1f);
    }

    private void Start()
    {
        LoadLevel(MenuManager.SelectedLevel);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
            return;
        }

        if (levelWon)
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                // 最后一关通关后按空格回菜单，不再原地重开本关
                if (currentLevel >= levelCount)
                    UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
                else
                    LoadLevel(currentLevel + 1);
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.R)) { LoadLevel(currentLevel); return; }
        if (Input.GetKeyDown(KeyCode.Z)) { DoUndo(); return; }
        if (Input.GetKeyDown(KeyCode.H)) { DoHint(); return; }

        Vector2Int? dir = ReadDirection();
        if (dir.HasValue && !isMoving)
            StartCoroutine(DoMove(dir.Value));
    }

    // ---------- 供 UI 按钮调用 ----------

    public void RestartLevel() { LoadLevel(currentLevel); }
    public void BackToMenu() { UnityEngine.SceneManagement.SceneManager.LoadScene("Menu"); }
    public void ToggleAudio() { if (audioMgr != null) audioMgr.ToggleBGM(); }

    /// <summary>H 键 / UI：BFS 求解当前局面，显示建议方向与最少剩余步数</summary>
    public void DoHint()
    {
        if (isMoving || levelWon || grid == null) return;

        HintSolver.HintResult hint = HintSolver.Solve(grid);
        if (hint.solved)
        {
            Vector2Int d = hint.nextMove;
            string arrow = d.y > 0 ? "上" : d.y < 0 ? "下" : d.x > 0 ? "右" : "左";
            ui.SetHint("提示：向" + arrow + "走（最优还需 " + hint.optimalSteps + " 步）");
        }
        else
        {
            ui.SetHint("当前局面已无解！按 Z 撤销或 R 重开");
        }
        audioMgr.Play("move");
    }

    private Vector2Int? ReadDirection()
    {
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) return DirUp;
        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) return DirDown;
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) return DirLeft;
        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) return DirRight;
        return null;
    }

    /// <summary>执行一步移动：规则层判定 → 撤销栈记录 → 表现层动画/音效 → 判胜</summary>
    private IEnumerator DoMove(Vector2Int dir)
    {
        MoveRecord? rec = grid.TryMove(dir);
        if (rec == null) yield break;                 // 撞墙/推不动，无反应

        isMoving = true;
        undo.Push(rec.Value);

        audioMgr.Play(rec.Value.boxFrom.HasValue ? "push" : "move");

        // 玩家缓动位移，同时在两帧走路贴图间切换（产生迈步动画）
        SpriteRenderer playerSr = playerTf.GetComponent<SpriteRenderer>();
        if (playerSr != null) playerSr.sprite = PixelArt.PlayerStep;
        yield return TweenStep(playerTf, ToWorld(rec.Value.playerTo), 0.12f, playerSr);
        if (playerSr != null) playerSr.sprite = PixelArt.Player;

        // 箱子缓动位移 + 归位特效
        if (rec.Value.boxFrom.HasValue)
        {
            Box boxView = boxMap[rec.Value.boxFrom.Value];
            boxMap.Remove(rec.Value.boxFrom.Value);
            boxMap[rec.Value.boxTo.Value] = boxView;

            yield return Tween(boxView.transform, ToWorld(rec.Value.boxTo.Value), 0.12f);
            bool onGoal = grid.IsGoal(rec.Value.boxTo.Value);
            boxView.SetOnGoal(onGoal);
            if (onGoal)
            {
                audioMgr.Play("goal");
                StartCoroutine(boxView.Pop());   // 归位弹跳 + 闪光
            }
        }

        ui.SetSteps(grid.Steps);
        ui.ClearHint();
        isMoving = false;

        if (grid.IsWon())
            StartCoroutine(OnWin());
    }

    /// <summary>撤销：出栈 → 规则层还原 → 表现层瞬间归位</summary>
    public void DoUndo()
    {
        if (undo.Count == 0 || isMoving) return;

        MoveRecord rec = undo.Pop();
        grid.Undo(rec);

        playerTf.position = ToWorld(rec.playerFrom);
        if (rec.boxFrom.HasValue)
        {
            Box boxView = boxMap[rec.boxTo.Value];
            boxMap.Remove(rec.boxTo.Value);
            boxMap[rec.boxFrom.Value] = boxView;
            boxView.transform.position = ToWorld(rec.boxFrom.Value);
            boxView.SetOnGoal(grid.IsGoal(rec.boxFrom.Value));
        }

        ui.SetSteps(grid.Steps);
        ui.ClearHint();
        audioMgr.Play("move");
    }

    /// <summary>加载关卡：读文本 → 解析 → 清空旧场景 → 生成墙体/地板/目标/箱子/玩家</summary>
    public void LoadLevel(int index)
    {
        currentLevel = Mathf.Clamp(index, 1, levelCount);

        TextAsset asset = Resources.Load<TextAsset>("Levels/level" + currentLevel);
        if (asset == null)
        {
            Debug.LogError("找不到关卡文件 Levels/level" + currentLevel + ".txt");
            return;
        }

        grid = LevelLoader.Parse(asset.text);
        undo.Clear();
        boxMap.Clear();

        // 开局时用 BFS 算出本关最优步数（星级评价的基准）
        HintSolver.HintResult hint = HintSolver.Solve(grid);
        currentOptimal = hint.solved ? hint.optimalSteps : -1;

        // 清理旧关卡：先把子节点收进数组，再逐个隐藏并销毁。
        // 注意：不能在 foreach levelRoot 的同时改子节点（如 SetParent），否则枚举会跳过
        // 部分物体，上一关的箱子/目标会残留在场景里叠加（正是关卡 2/3/4 画面错乱的原因）。
        // Destroy 延迟到帧末，所以先 SetActive(false) 让旧物体本帧立即不再渲染。
        Transform[] oldChildren = new Transform[levelRoot.childCount];
        for (int i = 0; i < levelRoot.childCount; i++)
            oldChildren[i] = levelRoot.GetChild(i);
        foreach (Transform child in oldChildren)
        {
            child.gameObject.SetActive(false);   // 立即隐藏，避免与下一关同帧重叠
            Destroy(child.gameObject);            // 帧末真正销毁
        }

        // 2D 正交相机的绘制顺序由 sortingOrder 决定。地板与目标原本都是 0，
        // 同层绘制顺序不稳定：从菜单整场景重载时正常，按空格原地换关时会被地板盖住。
        // 这里显式错开层级，保证任何入口下都是 地板 < 目标 < 墙 < 箱子 < 玩家。
        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                Vector2Int p = new Vector2Int(x, y);
                Vector3 world = ToWorld(p);
                if (grid.IsWall(p))
                {
                    GameObject go = Instantiate(wallPrefab, world, Quaternion.identity, levelRoot);
                    PixelArt.Apply(go, PixelArt.Wall);
                    SetOrder(go, 2);
                }
                else
                {
                    GameObject floor = Instantiate(floorPrefab, world, Quaternion.identity, levelRoot);
                    PixelArt.Apply(floor, PixelArt.Floor);
                    SetOrder(floor, 0);
                    if (grid.IsGoal(p))
                    {
                        GameObject goal = Instantiate(goalPrefab, world, Quaternion.identity, levelRoot);
                        PixelArt.Apply(goal, PixelArt.Goal);
                        SetOrder(goal, 1);
                    }
                }
            }
        }

        foreach (Vector2Int p in grid.Boxes)
        {
            GameObject go = Instantiate(boxPrefab, ToWorld(p), Quaternion.identity, levelRoot);
            SetOrder(go, 3);
            Box boxView = go.GetComponent<Box>();
            boxView.GridPos = p;
            boxView.SetOnGoal(grid.IsGoal(p));
            boxMap[p] = boxView;
        }

        GameObject playerGo = Instantiate(playerPrefab, ToWorld(grid.Player), Quaternion.identity, levelRoot);
        PixelArt.Apply(playerGo, PixelArt.Player);
        SetOrder(playerGo, 4);
        playerTf = playerGo.transform;

        ui.SetLevel(currentLevel, levelCount);
        ui.SetSteps(0);
        ui.ClearHint();
        ui.HideWin();
        levelWon = false;
        isMoving = false;
    }

    /// <summary>过关结算：星级 + 存档 + 胜利面板</summary>
    private IEnumerator OnWin()
    {
        levelWon = true;
        audioMgr.Play("win");

        // 星级基准优先用 BFS 算出的最优步数，手动值只作兜底
        int par = currentOptimal > 0
            ? currentOptimal
            : (parSteps != null && parSteps.Length >= currentLevel ? parSteps[currentLevel - 1] : grid.Steps);
        int stars = grid.Steps <= par ? 3 : (grid.Steps <= par * 2 ? 2 : 1);

        SaveProgress(stars);

        if (currentLevel >= levelCount)
        {
            // 全部通关：统计各关星数，显示总结画面
            int total = 0;
            SaveData data = SaveManager.Load();
            if (data != null && data.stars != null)
                for (int i = 0; i < data.stars.Length && i < levelCount; i++)
                    total += data.stars[i];
            ui.ShowFinalWin(total, levelCount);
        }
        else
        {
            ui.ShowWin(grid.Steps, par, stars);
        }
        yield break;
    }

    private void SaveProgress(int stars)
    {
        SaveData data = SaveManager.Load() ?? new SaveData();
        if (data.stars == null || data.stars.Length != levelCount)
        {
            data.stars = new int[levelCount];
            data.bestSteps = new int[levelCount];
        }

        int i = currentLevel - 1;
        if (currentLevel < levelCount && data.unlockedLevel < currentLevel + 1)
            data.unlockedLevel = currentLevel + 1;
        if (data.bestSteps[i] == 0 || grid.Steps < data.bestSteps[i])
            data.bestSteps[i] = grid.Steps;
        if (stars > data.stars[i])
            data.stars[i] = stars;

        SaveManager.Save(data);
    }

    // ---------- 工具 ----------

    /// <summary>网格坐标 → 世界坐标</summary>
    private Vector3 ToWorld(Vector2Int p)
        => origin + new Vector2(p.x * cellSize, p.y * cellSize);

    /// <summary>运行时统一指定绘制层级，保证换关时地板不盖住目标点</summary>
    private static void SetOrder(GameObject go, int order)
    {
        if (go == null) return;
        SpriteRenderer[] srs = go.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (SpriteRenderer sr in srs) sr.sortingOrder = order;
    }

    /// <summary>位置缓动（课内"动画"知识点：插值而非瞬移）</summary>
    private static IEnumerator Tween(Transform t, Vector3 target, float duration)
    {
        Vector3 start = t.position;
        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            t.position = Vector3.Lerp(start, target, Mathf.Clamp01(time / duration));
            yield return null;
        }
        t.position = target;
    }

    /// <summary>带走路帧切换的缓动：移动途中在两帧间来回切，模拟迈步。</summary>
    private static IEnumerator TweenStep(Transform t, Vector3 target, float duration, SpriteRenderer sr)
    {
        Vector3 start = t.position;
        float time = 0f;
        int lastFrame = 0;
        while (time < duration)
        {
            time += Time.deltaTime;
            t.position = Vector3.Lerp(start, target, Mathf.Clamp01(time / duration));
            if (sr != null)
            {
                int frame = Mathf.FloorToInt(time / (duration * 0.25f)) % 2;
                if (frame != lastFrame)
                {
                    sr.sprite = frame == 0 ? PixelArt.PlayerStep : PixelArt.Player;
                    lastFrame = frame;
                }
            }
            yield return null;
        }
        t.position = target;
    }
}
