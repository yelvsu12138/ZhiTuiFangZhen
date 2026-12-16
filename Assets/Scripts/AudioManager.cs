using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 音效管理：按名字播放音效（单例）。
/// 4 个音效放在 Assets/Resources/Audio/ 下（move / push / goal / win），
/// 启动时自动加载，文件名即播放名——无需在 Inspector 手动拖 Clips。
/// 这是课内"音频"知识点；同时保留 Clips 数组以兼容手动拖入的旧方式。
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] private AudioClip[] clips;

    private readonly Dictionary<string, AudioClip> map = new Dictionary<string, AudioClip>();
    private AudioSource src;

    private void Awake()
    {
        Instance = this;
        src = GetComponent<AudioSource>();

        // 优先自动读取 Resources/Audio 下的音效（文件名即播放名）
        string[] names = { "move", "push", "goal", "win" };
        foreach (string n in names)
        {
            AudioClip c = Resources.Load<AudioClip>("Audio/" + n);
            if (c != null) map[n] = c;
        }

        // 兼容旧方式：Inspector 手动拖进 Clips 的以同名覆盖
        if (clips != null)
            foreach (AudioClip clip in clips)
                if (clip != null) map[clip.name] = clip;
    }

    public void Play(string clipName)
    {
        if (map.TryGetValue(clipName, out AudioClip clip))
            src.PlayOneShot(clip);
        else
            Debug.LogWarning("没有名为 " + clipName + " 的音效（检查 Resources/Audio 或 Inspector 的 Clips）");
    }
}
