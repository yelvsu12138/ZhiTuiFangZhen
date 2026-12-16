using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 存档数据结构（JSON 序列化）：解锁进度、每关星数、每关最少步数。
/// </summary>
[Serializable]
public class SaveData
{
    public int unlockedLevel = 1;
    public int[] stars;
    public int[] bestSteps;
}

/// <summary>
/// 存档读写：JSON 存到 Application.persistentDataPath（跨平台安全路径）。
/// 这是课内"存档"知识点。
/// </summary>
public static class SaveManager
{
    private static string FilePath
        => Path.Combine(Application.persistentDataPath, "zhi_tui_fang_zhen.json");

    public static SaveData Load()
    {
        if (!File.Exists(FilePath)) return null;
        try
        {
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
        }
        catch (Exception e)
        {
            Debug.LogWarning("存档读取失败：" + e.Message);
            return null;
        }
    }

    public static void Save(SaveData data)
    {
        File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
    }

    /// <summary>调试用：删除存档</summary>
    public static void Delete()
    {
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }
}
