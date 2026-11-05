using System.Collections;
using UnityEngine;

/// <summary>How one rain shower ended, best result first.</summary>
public enum RainResult
{
    /// <summary>Watered a flower that had not bloomed yet.</summary>
    Hit,
    /// <summary>Landed on a flower that had already bloomed.</summary>
    RepeatHit,
    /// <summary>Landed on the frog.</summary>
    FrogHit,
    /// <summary>Landed on the ground.</summary>
    Miss
}

/// <summary>What was happening when the player started a shower.</summary>
public struct RainShot
{
    public int attemptIndex;
    public float startedAtSec;
    public float startCloudX;
    public bool cloudMoving;
}

public class RainDrop : MonoBehaviour
{
    public float fallSpeed = 5f; // Fall speed, adjustable in the Inspector
    public bool isFalling = true;
    [System.NonSerialized] public RainShot shot;
    private bool resolved;
    private RainResult landing;
    private void Update()
    {
        if (!isFalling) return;// Move the raindrop downward
        transform.Translate(Vector3.down * fallSpeed * Time.deltaTime, Space.World);
    }
    private void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.CompareTag("Flower"))
        {
            // A wide shower can land on two flowers at once, and both should bloom.
            Flower flower = other.gameObject.GetComponent<Flower>();
            Land(flower.isWatered ? RainResult.RepeatHit : RainResult.Hit);
            flower.GetWatered();
        }
        else if (other.gameObject.CompareTag("Terrain"))
        {
            Land(RainResult.Miss);
        }
        else if (other.gameObject.CompareTag("PauseUI"))
        {
            Land(RainResult.FrogHit);
        }
    }

    /// <summary>
    /// A shower has many colliders, so one landing can report several collisions.
    /// It still counts as one result: the best of those reported in that physics step.
    /// </summary>
    private void Land(RainResult result)
    {
        if (resolved)
        {
            return;
        }

        if (isFalling || result < landing)
        {
            landing = result;
        }

        if (isFalling)
        {
            isFalling = false;
            StartCoroutine(RecordLandingAndFade());
        }
    }

    private IEnumerator RecordLandingAndFade()
    {
        yield return new WaitForFixedUpdate();
        resolved = true;
        FlowerGameManager.Instance.RecordRainResult(landing, shot, transform.position.x);
        yield return FadeOutAndDestroy();
    }


    private IEnumerator FadeOutAndDestroy()
    {
        float fadeDuration = 1f; // Fade duration; adjust as needed
        float elapsedTime = 0;

        // Get Renderer components from all children
        Renderer[] renderers = GetComponentsInChildren<Renderer>();

        // Initialize the original color array
        Color[] originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            originalColors[i] = renderers[i].material.color;
        }

        while (elapsedTime < fadeDuration)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                float alpha = Mathf.Lerp(1.0f, 0.0f, elapsedTime / fadeDuration);
                renderers[i].material.color = new Color(originalColors[i].r, originalColors[i].g, originalColors[i].b, alpha);
            }

            elapsedTime += Time.deltaTime; // Update elapsed time
            yield return null; // Wait for the next frame
        }

        Destroy(gameObject); // Destroy this object when finished
    }
}
