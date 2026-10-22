using UnityEngine;

public class TargetHitProxy : MonoBehaviour
{
    public EagleTargetController controller;

    private void OnTriggerEnter(Collider other)
    {
        if (controller == null) return;

        if (other.CompareTag("Bullet"))
        {
            controller.HandleHitWithArrow(other);
            
        }
    }
}
