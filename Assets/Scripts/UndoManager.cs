using System.Collections.Generic;

/// <summary>
/// 撤销系统：栈式命令记录。每走一步 Push 一次记录，按 Z 出栈逆向还原。
/// （这是"命令模式"的简化应用）
/// </summary>
public class UndoManager
{
    private readonly Stack<MoveRecord> stack = new Stack<MoveRecord>();

    public int Count => stack.Count;

    public void Push(MoveRecord rec) => stack.Push(rec);

    public MoveRecord Pop() => stack.Pop();

    public void Clear() => stack.Clear();
}
