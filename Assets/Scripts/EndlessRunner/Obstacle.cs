using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Obstacle : MonoBehaviour
{
    CartMovement cart;
    void Start()
    {
        cart = FindAnyObjectByType<CartMovement>();
    }


    private void OnTriggerEnter(Collider other)
    {
        CartGameManager.Instance.health -= 10;
    }
}
