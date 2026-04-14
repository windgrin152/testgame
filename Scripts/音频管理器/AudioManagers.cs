using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum SoundType
{
    OneShotSFX,
    LoopingSFX,
    BGM
}
[System.Serializable]
public class BGMGroupItem
{
    public AudioSource source;
    [HideInInspector] // 在 Inspector 中隐藏，因为我们会在运行时设置它
    public float originalVolume;
}
public class AudioManagers : MonoBehaviour
{
    public static AudioManagers Instance { get; private set; }

    [Header("背景音乐设置")]
    // **注意：您原来的代码中有重复的 [Header("背景音乐设置")] 和 bgmSource 变量，这里保留列表结构**
    // public AudioSource bgmSource; 
    public List<BGMGroupItem> bgmGroup;

    [Header("音效限制")]
    [Tooltip("相同短音效的最大同时播放数量")]
    public int maxSameOneShotSounds = 10;
    [Tooltip("相同循环音效的最大同时播放数量")]
    public int maxSameLoopingSounds = 10;

    // ======== 【新增】冷却时间变量 ========
    [Tooltip("相同短音效的播放冷却时间（秒）。在此时间内重复播放将被忽略。")]
    [Range(0f, 1f)]
    public float oneShotCooldown = 0.2f; // 默认为 0.2 秒
    // ===================================

    [Header("音量设置")]
    [Range(0f, 1f)]
    public float bgmVolume = 1f;
    [Range(0f, 1f)]
    public float sfxVolume = 1f;


    [Header("UI 绑定")]
    public Slider bgmSlider;
    public Slider sfxSlider;

    // 存储正在播放的短音效，按音效剪辑分组
    private readonly Dictionary<AudioClip, List<AudioSource>> activeOneShotSourcesByClip = new Dictionary<AudioClip, List<AudioSource>>();

    // 存储正在播放的循环音效，按音效剪辑分组
    private readonly Dictionary<AudioClip, List<AudioSource>> activeLoopingSourcesByClip = new Dictionary<AudioClip, List<AudioSource>>();

    // ======== 【新增】用于冷却时间检查的字典 ========
    // 存储上一次播放短音效的时间
    private readonly Dictionary<AudioClip, float> lastOneShotTimeByClip = new Dictionary<AudioClip, float>();
    // ==============================================

    // 存储循环音效与实例ID的映射
    private readonly Dictionary<int, AudioSource> loopingSourcesByInstanceID = new Dictionary<int, AudioSource>();

    private bool canPlaySound = true;

    // 在类顶部添加新的成员变量
    private const string BGM_VOLUME_KEY = "BGMVolume";
    private const string SFX_VOLUME_KEY = "SFXVolume";




    private void Awake()
    {
        Instance = this;

        // 初始化背景音乐音量
        foreach (var bgmItem in bgmGroup)
        {
            if (bgmItem.source != null)
            {
                bgmItem.originalVolume = bgmItem.source.volume;
                bgmItem.source.volume *= bgmVolume;
            }
        }
        LoadVolumeSettings();

        // ============= 【新增】 Slider 初始化和监听器注册 =============
        if (bgmSlider != null)
        {
            // 设置滑块的初始值
            bgmSlider.value = bgmVolume;
            // 绑定事件：当滑块值改变时，调用 SetBGMVolume 方法
            bgmSlider.onValueChanged.AddListener(SetBGMVolume);
        }

        if (sfxSlider != null)
        {
            // 设置滑块的初始值
            sfxSlider.value = sfxVolume;
            // 绑定事件：当滑块值改变时，调用 SetSFXVolume 方法
            sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        }
        // =============================================================
    }

    // 【修改】SetBGMVolume 方法 - 添加保存功能
    public void SetBGMVolume(float volume)
    {
        bgmVolume = Mathf.Clamp01(volume);

        // 遍历所有背景音乐音源并更新音量
        foreach (var bgmItem in bgmGroup)
        {
            if (bgmItem.source != null)
            {
                // 新的音量 = 原始音量 * 全局音量
                bgmItem.source.volume = bgmItem.originalVolume * bgmVolume;
            }
        }

        // 【新增】保存设置
        SaveVolumeSettings();
    }

    // 【修改】SetSFXVolume 方法 - 添加保存功能
    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);

        // 更新所有循环音效的音量
        foreach (var clipList in activeLoopingSourcesByClip.Values)
        {
            foreach (var source in clipList)
            {
                if (source != null)
                {
                    source.volume = sfxVolume;
                }
            }
        }

        // 【新增】保存设置
        SaveVolumeSettings();
    }

    /// <summary>
    /// 统一的播放音效方法
    /// </summary>
    /// <param name="clip">要播放的音频剪辑</param>
    /// <param name="type">音效类型 (BGM, LoopingSFX, OneShotSFX)</param>
    /// <param name="volumeMultiplier">音量乘数 (0-1)，会与全局音量相乘</param>
    /// <param name="instanceID">如果为循环音效，传入调用者的实例ID</param>
    public AudioSource PlaySound(AudioClip clip, SoundType type, float volumeMultiplier = 1f, int instanceID = 0)
    {
        if (clip == null) return null;

        // 在 switch 外部声明变量
        float finalVolume;

        switch (type)
        {
            case SoundType.BGM:
                BGMGroupItem bgmItem = bgmGroup.Find(item => item.source != null && item.source.clip == clip);
                if (bgmItem != null)
                {
                    // 只在这里赋值，不重复声明
                    finalVolume = bgmItem.originalVolume * bgmVolume;
                    return PlayBGM(bgmItem, finalVolume);
                }
                else
                {
                    Debug.LogWarning($"未找到与 {clip.name} 对应的背景音乐源。");
                    return null;
                }

            case SoundType.LoopingSFX:
                // 只在这里赋值，不重复声明
                finalVolume = sfxVolume * volumeMultiplier;
                return PlayLoopingSoundEffect(clip, finalVolume, instanceID);

            case SoundType.OneShotSFX:
                // 只在这里赋值，不重复声明
                finalVolume = sfxVolume * volumeMultiplier;
                return PlayOneShotSoundEffect(clip, finalVolume);

            default:
                Debug.LogWarning("未知的音效类型: " + type);
                return null;
        }
    }

    // 修改 PlayBGM 方法的签名和内部实现
    private AudioSource PlayBGM(BGMGroupItem bgmItem, float volume)
    {
        // 检查 bgmItem 是否有效
        if (bgmItem == null || bgmItem.source == null)
        {
            return null;
        }

        // 设置音量并播放
        bgmItem.source.volume = volume;
        // 检查是否正在播放，或者播放的 clip 是否匹配
        if (!bgmItem.source.isPlaying || bgmItem.source.clip != bgmItem.source.clip)
        {
            bgmItem.source.Play();
        }

        return bgmItem.source;
    }

    private AudioSource PlayOneShotSoundEffect(AudioClip clip, float volume)
    {
        // ======== 【修改】新增冷却时间检查逻辑 ========
        if (lastOneShotTimeByClip.TryGetValue(clip, out float lastPlayTime))
        {
            // 如果当前时间与上次播放时间之差小于冷却时间，则忽略本次播放
            if (Time.time - lastPlayTime < oneShotCooldown)
            {
                // Debug.Log($"音效 {clip.name} 播放过于频繁，跳过本次播放。");
                return null;
            }
        }
        // ===========================================

        // 检查相同音效的播放数量是否达到上限
        if (IsSameOneShotSoundLimitReached(clip))
        {
            // 达到上限，不播放新音效
            return null;
        }

        // ======== 【修改】更新最后播放时间 ========
        // 只有通过了频率和数量检查，才更新播放时间
        lastOneShotTimeByClip[clip] = Time.time;
        // ========================================

        GameObject soundObj = new GameObject($"OneShotSFX_{clip.name}");
        soundObj.transform.SetParent(transform);
        AudioSource newSource = soundObj.AddComponent<AudioSource>();
        newSource.clip = clip;
        newSource.volume = volume;
        newSource.Play();

        // 将新创建的 AudioSource 添加到字典中
        AddOneShotSource(clip, newSource);

        // 启动一个协程，在音效播放结束后自动销毁
        StartCoroutine(DestroyOneShotAfterPlay(newSource, clip.length));

        return newSource;
    }

    private AudioSource PlayLoopingSoundEffect(AudioClip clip, float volume, int instanceID)
    {
        if (instanceID == 0)
        {
            Debug.LogError("循环音效必须传入一个非零的实例ID！");
            return null;
        }

        // 检查是否已经为该实例ID播放了循环音效
        if (loopingSourcesByInstanceID.TryGetValue(instanceID, out AudioSource existingSource))
        {
            // 如果已经播放，直接返回现有的 AudioSource
            return existingSource;
        }

        // 检查相同音效的播放数量是否达到上限
        if (IsSameLoopingSoundLimitReached(clip))
        {
            Debug.LogWarning($"相同循环音效 {clip.name} 数量达到上限，无法播放新的音效。");
            return null;
        }

        GameObject soundObj = new GameObject($"LoopingSFX_{clip.name}");
        soundObj.transform.SetParent(transform);
        AudioSource newSource = soundObj.AddComponent<AudioSource>();
        newSource.clip = clip;
        newSource.volume = volume;
        newSource.loop = true;
        newSource.Play();

        // 添加到字典中
        AddLoopingSource(clip, newSource);
        loopingSourcesByInstanceID[instanceID] = newSource;

        return newSource;
    }

    /// <summary>
    /// 检查相同短音效的播放数量是否达到上限
    /// </summary>
    private bool IsSameOneShotSoundLimitReached(AudioClip clip)
    {
        if (activeOneShotSourcesByClip.TryGetValue(clip, out List<AudioSource> sources))
        {
            // 清理已完成的音效
            sources.RemoveAll(source => source == null || !source.isPlaying);

            // 检查数量是否达到上限
            return sources.Count >= maxSameOneShotSounds;
        }
        return false;
    }

    /// <summary>
    /// 检查相同循环音效的播放数量是否达到上限
    /// </summary>
    private bool IsSameLoopingSoundLimitReached(AudioClip clip)
    {
        if (activeLoopingSourcesByClip.TryGetValue(clip, out List<AudioSource> sources))
        {
            // 清理已完成的音效
            sources.RemoveAll(source => source == null || !source.isPlaying);

            // 检查数量是否达到上限
            return sources.Count >= maxSameLoopingSounds;
        }
        return false;
    }

    /// <summary>
    /// 添加短音效到字典中
    /// </summary>
    private void AddOneShotSource(AudioClip clip, AudioSource source)
    {
        if (!activeOneShotSourcesByClip.ContainsKey(clip))
        {
            activeOneShotSourcesByClip[clip] = new List<AudioSource>();
        }
        activeOneShotSourcesByClip[clip].Add(source);
    }

    /// <summary>
    /// 添加循环音效到字典中
    /// </summary>
    private void AddLoopingSource(AudioClip clip, AudioSource source)
    {
        if (!activeLoopingSourcesByClip.ContainsKey(clip))
        {
            activeLoopingSourcesByClip[clip] = new List<AudioSource>();
        }
        activeLoopingSourcesByClip[clip].Add(source);
    }

    // 协程：在短音效播放结束后销毁 AudioSource
    private IEnumerator DestroyOneShotAfterPlay(AudioSource source, float clipLength)
    {
        // 优化：等待音效播放结束，使用 WaitForSeconds 更准确
        yield return new WaitForSeconds(clipLength);

        // 如果音源仍然在播放（防止提前销毁），则等待其停止
        // 在实际应用中，如果 AudioSource 播完即停，此 while 循环可能是不必要的，
        // 但为了安全起见，保留它确保音效确实停止
        while (source != null && source.isPlaying)
        {
            yield return null;
        }

        // 从字典中移除
        if (source != null)
        {
            RemoveOneShotSource(source);
            Destroy(source.gameObject);
        }
    }

    /// <summary>
    /// 从字典中移除短音效
    /// </summary>
    private void RemoveOneShotSource(AudioSource source)
    {
        // 遍历所有键值对来查找并移除源
        foreach (var kvp in activeOneShotSourcesByClip)
        {
            if (kvp.Value.Contains(source))
            {
                kvp.Value.Remove(source);
                // 优化：如果列表为空，可以移除键
                if (kvp.Value.Count == 0)
                {
                    // 使用临时列表存储需要移除的键，因为不能在 foreach 中修改字典
                    // 但由于这里使用了 break，所以不需要临时列表，但最好检查一下
                    // 由于 kvp.Value.Remove(source) 是在当前列表中操作的，所以是安全的。
                }
                break;
            }
        }
    }

    /// <summary>
    /// 停止一个循环音效并渐弱
    /// </summary>
    /// <param name="instanceID">调用者的实例ID</param>
    /// <param name="fadeOutTime">渐弱时间，单位秒</param>
    public void StopLoopingSoundEffect(int instanceID, float fadeOutTime = 1f)
    {
        if (loopingSourcesByInstanceID.TryGetValue(instanceID, out AudioSource sourceToStop))
        {
            StartCoroutine(FadeOutAndDestroyLooping(sourceToStop, instanceID, fadeOutTime));
        }
    }

    // 协程：音量渐弱并销毁循环音效
    private IEnumerator FadeOutAndDestroyLooping(AudioSource source, int instanceID, float fadeOutTime)
    {
        if (source == null)
        {
            loopingSourcesByInstanceID.Remove(instanceID); // 清理死引用
            yield break;
        }

        float startVolume = source.volume;
        float timer = 0f;

        while (timer < fadeOutTime)
        {
            timer += Time.deltaTime;
            // 检查 source 是否在循环过程中被外部销毁
            if (source != null)
            {
                source.volume = Mathf.Lerp(startVolume, 0f, timer / fadeOutTime);
            }
            yield return null;
        }

        if (source != null)
        {
            source.Stop();
            RemoveLoopingSource(source);
            Destroy(source.gameObject);
        }

        // 确保实例ID被移除，即使 source 在渐弱结束前被销毁
        loopingSourcesByInstanceID.Remove(instanceID);
    }

    /// <summary>
    /// 从字典中移除循环音效
    /// </summary>
    private void RemoveLoopingSource(AudioSource source)
    {
        foreach (var kvp in activeLoopingSourcesByClip)
        {
            if (kvp.Value.Contains(source))
            {
                kvp.Value.Remove(source);
                // 同样，如果列表为空，可以移除键，但不是必须的，保留现有的遍历逻辑
                break;
            }
        }
    }

    // 带CD的音效播放函数
    public void PlaySoundWithCooldown(AudioClip spawnSound, float soundVolume)
    {
        if (canPlaySound)
        {
            // 播放音效
          PlaySound(spawnSound, SoundType.OneShotSFX, soundVolume);

            // 开始CD
            StartCoroutine(SoundCooldownRoutine());
        }
    }

    // CD协程
    private IEnumerator SoundCooldownRoutine()
    {
        canPlaySound = false;
        yield return new WaitForSeconds(5f); // 2秒CD
        canPlaySound = true;
    }

    // 【新增】保存音量设置到 PlayerPrefs
    private void SaveVolumeSettings()
    {
        PlayerPrefs.SetFloat(BGM_VOLUME_KEY, bgmVolume);
        PlayerPrefs.SetFloat(SFX_VOLUME_KEY, sfxVolume);
        PlayerPrefs.Save();
    }

    // 【新增】从 PlayerPrefs 读取音量设置
    private void LoadVolumeSettings()
    {
        bgmVolume = PlayerPrefs.GetFloat(BGM_VOLUME_KEY, 1f);
        sfxVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);
    }
}