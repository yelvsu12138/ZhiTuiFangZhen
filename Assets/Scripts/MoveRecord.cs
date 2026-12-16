using UnityEngine;

/// <summary>
/// 一次移动的完整记录（撤销系统用的"命令"）。
/// boxFrom/boxTo 为可空：只有推箱子的那一步才有值。
/// </summary>
public struct MoveRecord
{
    public Vector2Int playerFrom;
    public Vector2Int playerTo;
    public Vector2Int? boxFrom;
    public Vector2Int? boxTo;
}
