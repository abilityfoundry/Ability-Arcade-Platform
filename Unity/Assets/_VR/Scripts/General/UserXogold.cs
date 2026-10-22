using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
public class UserXogold : MonoBehaviour
{

   
    public TMP_Text currencyText; // 引用 TextMeshPro 的 UI 组件
    private void Start()
    {
        UpdateCurrencyDisplay(GameManager.instance.gameData.Xogold);
    }
    private void OnEnable()
    {
      
        GameManager.instance.OnCurrencyChanged += UpdateCurrencyDisplay;
    }

    private void OnDisable()
    {
        
        GameManager.instance.OnCurrencyChanged -= UpdateCurrencyDisplay;
    }


    private void UpdateCurrencyDisplay(int newCurrency)
    {
        currencyText.text = XogoCopy.Format(XogoCopy.Key.XogoldHud, newCurrency);
    }

}
