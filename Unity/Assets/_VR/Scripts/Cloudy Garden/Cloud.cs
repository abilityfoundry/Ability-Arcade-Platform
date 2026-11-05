using UnityEngine;
using DG.Tweening;

public class Cloud : GameItems
{
    CloudMovement cloudMovement;
    public GameObject rainPrefab;
    public AudioSource audioSource;
    Vector3 originalScale;

    private void Awake()
    {
        cloudMovement = GetComponent<CloudMovement>();
        originalScale = transform.localScale;
    }

    public override void GoNext()
    {
        cloudMovement.SwitchMovement();
    }

    public override void GoLast()
    {
    }

    public override void SelectItem()
    {
        MakeRain();
    }

    /// <summary>Drops a shower that was charging, so it cannot land in the next level.</summary>
    public void CancelPendingRain()
    {
        transform.DOKill();
        transform.localScale = originalScale;
    }

    public void MakeRain()
    {
        if (!FlowerGameManager.Instance.TryStartRain(out int attemptIndex, out float startedAtSec))
        {
            return;
        }

        RainShot shot = new RainShot
        {
            attemptIndex = attemptIndex,
            startedAtSec = startedAtSec,
            startCloudX = transform.position.x,
            cloudMoving = cloudMovement.IsMoving
        };

        transform.DOScale(originalScale * 1.2f, 0.5f).OnComplete(() =>
            {
                audioSource.Play();
                transform.DOScale(originalScale, 0.5f).OnComplete(() =>
                {
                    GameObject rain = Instantiate(rainPrefab, transform.position - new Vector3(0, 0, 0.01f), Quaternion.identity);
                    rain.GetComponent<RainDrop>().shot = shot;
                });
            });
    }
}
