using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 关卡解析器：把 Sokoban 文本格式的关卡文件解析成 GameGrid。
/// 字符含义：# 墙  @ 玩家  $ 箱子  . 目标点  * 箱子在目标点上  + 玩家在目标点上  空格 地板
/// 文件放在 Assets/Resources/Levels/level1.txt（数字递增）。
/// </summary>
public static class LevelLoader
{
    public static GameGrid Parse(string text)
    {
        string[] rawRows = text.Replace("\r", "").Split('\n');

        // 去掉文件末尾的空行
        List<string> rows = new List<string>(rawRows);
        while (rows.Count > 0 && rows[rows.Count - 1].Trim().Length == 0)
            rows.RemoveAt(rows.Count - 1);

        int height = rows.Count;
        int width = 0;
        foreach (string r in rows)
            width = Mathf.Max(width, r.Length);        // 支持每行长短不一

        GameGrid grid = new GameGrid(width, height);

        for (int rowIdx = 0; rowIdx < height; rowIdx++)
        {
            string row = rows[rowIdx];
            int y = height - 1 - rowIdx;               // 文本第一行是画面最上方 → y 最大
            for (int x = 0; x < width; x++)
            {
                char c = x < row.Length ? row[x] : ' ';
                switch (c)
                {
                    case '#':
                        grid.SetWall(x, y);
                        break;
                    case '@':
                        grid.SetPlayer(x, y);
                        break;
                    case '+':                          // 玩家站在目标点上
                        grid.SetPlayer(x, y);
                        grid.AddGoal(x, y);
                        break;
                    case '$':
                        grid.AddBox(x, y);
                        break;
                    case '.':
                        grid.AddGoal(x, y);
                        break;
                    case '*':                          // 箱子已经站在目标点上
                        grid.AddBox(x, y);
                        grid.AddGoal(x, y);
                        break;
                    // 空格 = 地板，无需处理
                }
            }
        }
        return grid;
    }
}
