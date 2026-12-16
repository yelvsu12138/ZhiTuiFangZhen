using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 网格规则引擎（纯逻辑类，不挂 GameObject，不含任何渲染代码）。
/// 本类的移动/推箱/判胜规则全部为本人实现 —— Unity 只负责呈现。
/// </summary>
public class GameGrid
{
    public int Width { get; private set; }
    public int Height { get; private set; }

    private bool[,] wall;                          // 是否为墙
    public HashSet<Vector2Int> Goals { get; } = new HashSet<Vector2Int>();   // 目标点集合
    public HashSet<Vector2Int> Boxes { get; } = new HashSet<Vector2Int>();   // 箱子坐标集合
    public Vector2Int Player { get; private set; }
    public int Steps { get; private set; }         // 当前步数

    public GameGrid(int width, int height)
    {
        Width = width;
        Height = height;
        wall = new bool[width, height];
    }

    public bool InBounds(Vector2Int p)
        => p.x >= 0 && p.y >= 0 && p.x < Width && p.y < Height;

    // ---------- 关卡初始化（供 LevelLoader 调用） ----------

    public void SetWall(int x, int y) => wall[x, y] = true;
    public void SetPlayer(int x, int y) => Player = new Vector2Int(x, y);
    public void AddBox(int x, int y) => Boxes.Add(new Vector2Int(x, y));
    public void AddGoal(int x, int y) => Goals.Add(new Vector2Int(x, y));

    /// <summary>越界或墙都算"不可通行"</summary>
    public bool IsWall(Vector2Int p) => !InBounds(p) || wall[p.x, p.y];

    public bool HasBox(Vector2Int p) => Boxes.Contains(p);
    public bool IsGoal(Vector2Int p) => Goals.Contains(p);

    /// <summary>判胜：所有箱子都在目标点上</summary>
    public bool IsWon()
    {
        foreach (Vector2Int b in Boxes)
            if (!Goals.Contains(b)) return false;
        return true;
    }

    /// <summary>
    /// 尝试按方向移动一格。
    /// 成功返回 MoveRecord（供撤销栈记录），失败（撞墙/推不动）返回 null。
    /// </summary>
    public MoveRecord? TryMove(Vector2Int dir)
    {
        Vector2Int target = Player + dir;
        if (IsWall(target)) return null;               // 前面是墙，不动

        MoveRecord rec = new MoveRecord();
        rec.playerFrom = Player;
        rec.playerTo = target;

        if (HasBox(target))                            // 前面有箱子 → 尝试推
        {
            Vector2Int boxTarget = target + dir;
            if (IsWall(boxTarget) || HasBox(boxTarget))
                return null;                           // 箱子后面是墙或另一个箱子 → 推不动

            rec.boxFrom = target;
            rec.boxTo = boxTarget;
            Boxes.Remove(target);
            Boxes.Add(boxTarget);
        }

        Player = target;
        Steps++;
        return rec;
    }

    /// <summary>撤销：按记录逆向还原（玩家与箱子位置、步数）</summary>
    public void Undo(MoveRecord rec)
    {
        Player = rec.playerFrom;
        if (rec.boxFrom.HasValue)
        {
            Boxes.Remove(rec.boxTo.Value);
            Boxes.Add(rec.boxFrom.Value);
        }
        if (Steps > 0) Steps--;
    }
}
