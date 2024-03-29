using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Book : GameItems
{

    
    public override void SelectItem()
    {

        ResetPotGame();

    }

    public void ResetPotGame() {

        PotGameManager.potGameManager.ResetPotGame();
    }
}
