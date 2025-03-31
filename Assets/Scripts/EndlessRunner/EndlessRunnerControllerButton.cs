using System;
using UnityEngine;

public class EndlessRunnerControllerButton : BaseButton
{
    public CartMovement CartMovement;

    // Delegates for the two mechanic actions.
    public Action FirstActionMechanic;
    public Action SecondActionMechanic;

    private void Awake()
    {
        // Set default mechanics.
        FirstActionMechanic = Jump;
        SecondActionMechanic = SetSecondActionMechanic;
    }

    public void FirstAction()
    {
        FirstActionMechanic?.Invoke();
        Debug.Log("First action performed.");
    }

    public void SecondAction()
    {
        SecondActionMechanic?.Invoke();
        Debug.Log("Second action performed.");
    }

    // Default first action: Jump.
    public void Jump()
    {
        CartMovement.Jump();
    }

    // Default second action: Switch lane.
    public void SwitchLane()
    {
       CartMovement.SwitchLane();
    }

    public void Shoot()
    {
        CartMovement.Shoot();
    }

    public void SetSecondActionMechanic()
    {
        if(CartGameManager.Instance.currentCartMovementMode == CartGameManager.CartMovementMode.SingleLane)
        {
            Shoot(); 
        }
        else  if(CartGameManager.Instance.currentCartMovementMode == CartGameManager.CartMovementMode.DualLane)
        {
            SwitchLane();
        }
    }
    
    // These methods allow you to change the actions from other scripts.
    public void SetFirstActionMechanic(Action newMechanic)
    {
        FirstActionMechanic = newMechanic;
    }

    public void SetSecondActionMechanic(Action newMechanic)
    {
        SecondActionMechanic = newMechanic;
    }
}