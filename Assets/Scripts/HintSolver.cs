using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// BFS 提示求解器 —— 本作"属于本人"的核心亮点。
/// 原理：把"玩家位置 + 所有箱子位置"定义为一个状态，从当前状态出发做广度优先搜索，
/// 每一步尝试四个方向（走动或推箱），首次搜到"所有箱子归位"的状态时，
/// 该状态记录的第一步方向就是提示，搜索深度就是最少剩余步数。
///
/// 简化取舍：完整推箱子求解是 PSPACE 难题，本作将关卡限制在 ≤2 箱、≤8×8，
/// 状态空间有限，BFS 毫秒级出解；并加入"角落死锁剪枝"（箱子被推进
/// 两个方向都夹墙且不在目标点的格子，直接放弃该分支）。
/// </summary>
public static class HintSolver
{
    /// <summary>求解结果：下一步方向 + 最少剩余步数</summary>
    public struct HintResult
    {
        public bool solved;
        public Vector2Int nextMove;     // solved 时有效：建议走的方向
        public int optimalSteps;        // solved 时有效：离通关最少还要几步
    }

    // 四个方向的遍历顺序（影响提示在多个最优解中选哪个，不影响步数）
    private static readonly Vector2Int[] Dirs =
    {
        new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(-1, 0), new Vector2Int(1, 0)
    };

    public static HintResult Solve(GameGrid grid)
    {
        HintResult r = new HintResult { solved = false };

        // ---------- 快照：BFS 期间绝不改动真实 grid，全部用副本 ----------
        int w = grid.Width, h = grid.Height;
        bool[,] wall = new bool[w, h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (grid.IsWall(new Vector2Int(x, y))) wall[x, y] = true;

        HashSet<Vector2Int> goals = new HashSet<Vector2Int>(grid.Goals);

        // 队列元素：状态（玩家 + 排序后的箱子列表）+ 路径第一步 + 搜索深度
        Queue<Node> queue = new Queue<Node>();
        HashSet<string> visited = new HashSet<string>();

        List<Vector2Int> startBoxes = SortedCopy(grid.Boxes);
        Node start = new Node { player = grid.Player, boxes = startBoxes, firstMove = Vector2Int.zero, depth = 0 };
        queue.Enqueue(start);
        visited.Add(Key(start.player, startBoxes));

        while (queue.Count > 0)
        {
            Node cur = queue.Dequeue();

            // 判胜：所有箱子都在目标点上
            bool won = true;
            foreach (Vector2Int b in cur.boxes)
                if (!goals.Contains(b)) { won = false; break; }
            if (won)
            {
                r.solved = true;
                r.nextMove = cur.firstMove;
                r.optimalSteps = cur.depth;
                return r;
            }

            foreach (Vector2Int dir in Dirs)
            {
                Vector2Int target = cur.player + dir;
                if (wall[target.x, target.y]) continue;         // 前面是墙

                List<Vector2Int> newBoxes = cur.boxes;

                if (cur.boxes.Contains(target))                  // 前面有箱子 → 推
                {
                    Vector2Int boxTo = target + dir;
                    if (wall[boxTo.x, boxTo.y] || cur.boxes.Contains(boxTo))
                        continue;                                // 推不动

                    // 角落死锁剪枝：箱子被推进"左右夹墙 且 上下夹墙"的非目标格，必死
                    if (!goals.Contains(boxTo))
                    {
                        bool horizontalWall = wall[boxTo.x - 1, boxTo.y] || wall[boxTo.x + 1, boxTo.y];
                        bool verticalWall   = wall[boxTo.x, boxTo.y - 1] || wall[boxTo.x, boxTo.y + 1];
                        if (horizontalWall && verticalWall) continue;
                    }

                    newBoxes = SortedCopy(cur.boxes);
                    newBoxes.Remove(target);
                    newBoxes.Add(boxTo);
                }

                Node next = new Node
                {
                    player = target,
                    boxes = newBoxes,
                    // 路径的第一步：起点层记录方向，之后一路继承
                    firstMove = cur.depth == 0 ? dir : cur.firstMove,
                    depth = cur.depth + 1
                };

                string key = Key(next.player, next.boxes);
                if (visited.Add(key))
                    queue.Enqueue(next);
            }
        }

        return r;   // 队列搜空仍无解（理论上我们的关卡不会出现）
    }

    // ---------- 内部工具 ----------

    private class Node
    {
        public Vector2Int player;
        public List<Vector2Int> boxes;      // 保持排序，保证状态键稳定
        public Vector2Int firstMove;
        public int depth;
    }

    private static List<Vector2Int> SortedCopy(IEnumerable<Vector2Int> src)
    {
        List<Vector2Int> list = new List<Vector2Int>(src);
        list.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return list;
    }

    /// <summary>状态唯一键：玩家坐标 + 箱子坐标串（去重的核心）</summary>
    private static string Key(Vector2Int p, List<Vector2Int> boxes)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append(p.x).Append(',').Append(p.y).Append('|');
        foreach (Vector2Int b in boxes)
            sb.Append(b.x).Append(',').Append(b.y).Append(';');
        return sb.ToString();
    }
}
