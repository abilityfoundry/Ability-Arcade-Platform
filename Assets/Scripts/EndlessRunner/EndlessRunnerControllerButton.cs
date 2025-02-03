using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EndlessRunnerControllerButton : BaseButton
{
    public CartMovement CartMovement;

    public void ButtonInvoked() {
        Jump();
    }

    void Jump() {
        CartMovement.Jump();
    }
}
