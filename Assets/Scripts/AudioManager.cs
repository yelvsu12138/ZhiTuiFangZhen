using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 音效管理：按名字播放音效（单例）+ 运行时合成的 8-bit 循环背景音乐。
/// 4 个音效放在 Assets/Resources/Audio/ 下（move / push / goal / win）。
/// BGM 用 AudioClip.Create 程序化生成方波+三角波芯片乐，不落盘、不占资源导入。
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] private AudioClip[] clips;
    [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.18f;

    private readonly Dictionary<string, AudioClip> map = new Dictionary<string, AudioClip>();
    private AudioSource src;        // 音效（PlayOneShot）
    private AudioSource bgmSrc;     // 背景音乐（独立循环，不被音效打断）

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

    private void Start()
    {
        StartBGM();
    }

    public void Play(string clipName)
    {
        if (map.TryGetValue(clipName, out AudioClip clip))
            src.PlayOneShot(clip);
        else
            Debug.LogWarning("没有名为 " + clipName + " 的音效（检查 Resources/Audio 或 Inspector 的 Clips）");
    }

    // ---------- 8-bit 背景音乐 ----------

    public void StartBGM()
    {
        if (bgmSrc != null)
        {
            if (!bgmSrc.isPlaying) bgmSrc.Play();
            return;
        }

        bgmSrc = gameObject.AddComponent<AudioSource>();
        bgmSrc.playOnAwake = false;
        bgmSrc.loop = true;
        bgmSrc.volume = bgmVolume;
        bgmSrc.clip = BuildChiptune();
        bgmSrc.Play();
    }

    /// <summary>暂停/继续 BGM（供 UI 静音按钮用）。</summary>
    public void ToggleBGM()
    {
        if (bgmSrc == null) return;
        if (bgmSrc.isPlaying) bgmSrc.Pause();
        else bgmSrc.UnPause();
    }

    /// <summary>程序化生成 8-bit 芯片音乐：方波主旋律 + 三角波贝斯，16 秒循环。</summary>
    private static AudioClip BuildChiptune()
    {
        const int sampleRate = 22050;
        const float beat = 0.2f;                       // 每拍时长（150 BPM 的八分音符感）
        int[] melody = {                               // MIDI 音高，0 表示休止
            72, 76, 79, 84, 79, 76, 74, 77,
            81, 77, 74, 72, 74, 76, 79, 0,
            72, 76, 79, 84, 86, 84, 81, 79,
            77, 74, 72, 74, 76, 72, 69, 0
        };
        int[] bass = {
            48, 0, 48, 0, 53, 0, 53, 0,
            50, 0, 50, 0, 55, 0, 55, 0,
            48, 0, 48, 0, 53, 0, 53, 0,
            45, 0, 45, 0, 43, 0, 43, 0
        };

        int samplesPerBeat = Mathf.RoundToInt(sampleRate * beat);
        int total = samplesPerBeat * melody.Length;
        float[] data = new float[total];

        for (int n = 0; n < melody.Length; n++)
        {
            int start = n * samplesPerBeat;
            float mf = melody[n] > 0 ? MidiToFreq(melody[n]) : 0f;
            float bf = bass[n] > 0 ? MidiToFreq(bass[n]) : 0f;

            for (int i = 0; i < samplesPerBeat; i++)
            {
                float t = i / (float)sampleRate;
                float env = Envelope(i, samplesPerBeat);   // 音符包络，避免爆音
                float s = 0f;
                if (mf > 0f) s += Square(mf * t) * 0.11f;  // 方波旋律
                if (bf > 0f) s += Triangle(bf * t) * 0.16f; // 三角波贝斯
                data[start + i] = s * env;
            }
        }

        AudioClip clip = AudioClip.Create("ChiptuneBGM", total, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static float MidiToFreq(int midi)
        => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

    private static float Square(float phaseCycles)
        => Mathf.Sin(phaseCycles * 2f * Mathf.PI) >= 0f ? 0.6f : -0.6f;

    private static float Triangle(float phaseCycles)
    {
        float p = phaseCycles - Mathf.Floor(phaseCycles);
        return (p < 0.5f ? (4f * p - 1f) : (3f - 4f * p)) * 0.8f;
    }

    private static float Envelope(int i, int length)
    {
        // 起音 4ms、释音 30ms，其余保持
        const int attackSamples = 90;
        int release = Mathf.Min(660, length / 3);
        if (i < attackSamples) return i / (float)attackSamples;
        if (i > length - release) return Mathf.Max(0f, (length - i) / (float)release);
        return 1f;
    }
}
