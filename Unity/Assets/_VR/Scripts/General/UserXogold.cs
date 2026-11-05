using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
public class UserXogold : MonoBehaviour
{

   
    public TMP_Text currencyText; // Reference to the TextMeshPro UI component

    // GameManager clears its static instance in OnDestroy, which can run before this
    // OnDisable during teardown, so unsubscribe from the instance actually subscribed to.
    private GameManager subscribedManager;

    private void Start()
    {
        if (subscribedManager != null)
        {
            UpdateCurrencyDisplay(subscribedManager.gameData.Xogold);
        }
    }
    private void OnEnable()
    {
        subscribedManager = GameManager.instance;
        if (subscribedManager != null)
        {
            subscribedManager.OnCurrencyChanged += UpdateCurrencyDisplay;
        }
    }

    private void OnDisable()
    {
        if (subscribedManager != null)
        {
            subscribedManager.OnCurrencyChanged -= UpdateCurrencyDisplay;
        }
        subscribedManager = null;
    }


    private void UpdateCurrencyDisplay(int newCurrency)
    {
        currencyText.text = XogoCopy.Format(XogoCopy.Key.XogoldHud, newCurrency);
    }

}
