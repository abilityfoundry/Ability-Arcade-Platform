using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AACSideOptionButton : BaseButton
{
  
    public override void Highlighted()
    {
        BonusElement.SetActive(true);

       
        Debug.Log(gameObject.name + "的下划线状态：" + BonusElement.activeSelf);
    }

    public override void DeHighlighted()
    {
        BonusElement.SetActive(false);
    }

}
