using System.Collections;
using UnityEngine;

public class AnimalSounds : MonoBehaviour
{
    private AudioSource audioSource;
    public AudioClip[] sounds; // 允许设置多个叫声，以增加多样性
    public float minDelay = 8f; // 最短间隔时间
    public float maxDelay = 25f; // 最长间隔时间

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        StartCoroutine(PlaySoundRandomly());
    }

    IEnumerator PlaySoundRandomly()
    {
        // 随机初始延迟，防止所有动物同时开始计时
        yield return new WaitForSeconds(Random.Range(0, maxDelay));

        while (true)
        {
            // 如果有多个叫声，随机选择一个播放
            if (sounds.Length > 0)
            {
                audioSource.clip = sounds[Random.Range(0, sounds.Length)];
                audioSource.Play();
            }

            // 随机等待一段时间后再次播放
            yield return new WaitForSeconds(Random.Range(minDelay, maxDelay));
        }
    }
}