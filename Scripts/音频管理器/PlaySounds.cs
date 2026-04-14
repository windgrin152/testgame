using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlaySounds : MonoBehaviour
{
    public AudioClip audioClip;
    public float soundVolume = 1;
    public float delaySeconds; // 设置延迟的时间（秒）

    void Start()
    {
        // 开启协程
        StartCoroutine(PlaySoundWithDelay());
    }

    IEnumerator PlaySoundWithDelay()
    {
        // 等待指定的秒数
        yield return new WaitForSeconds(delaySeconds);

        // 执行播放逻辑
        if (audioClip != null)
        {
            AudioManagers.Instance.PlaySound(audioClip, SoundType.OneShotSFX, soundVolume);
        }
    }
}