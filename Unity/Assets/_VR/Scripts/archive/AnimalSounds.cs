using System.Collections;
using UnityEngine;

public class AnimalSounds : MonoBehaviour
{
    private AudioSource audioSource;
    public AudioClip[] sounds; // Allow multiple calls for variety
    public float minDelay = 8f; // Minimum interval
    public float maxDelay = 25f; // Maximum interval

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        StartCoroutine(PlaySoundRandomly());
    }

    IEnumerator PlaySoundRandomly()
    {
        // Randomize the initial delay so animals do not all start together
        yield return new WaitForSeconds(Random.Range(0, maxDelay));

        while (true)
        {
            // Randomly choose a call when multiple clips are available
            if (sounds.Length > 0)
            {
                audioSource.clip = sounds[Random.Range(0, sounds.Length)];
                audioSource.Play();
            }

            // Wait for a random interval before playing again
            yield return new WaitForSeconds(Random.Range(minDelay, maxDelay));
        }
    }
}