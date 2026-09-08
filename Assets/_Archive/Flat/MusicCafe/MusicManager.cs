using UnityEngine;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;

    private void Awake()
    {
        Instance = this;
    }

    public void TurnOnEasyMode() { }

    public void TurnOffEasyMode() { }
}
