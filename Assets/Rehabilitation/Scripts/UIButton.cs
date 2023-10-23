using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class UIButton : MonoBehaviour
{
    public TextMeshProUGUI txt;
    public Image img;
    public GameObject childrenPanel;
    public GameObject fatherPanel;
    public GameObject ButtonParent;
    public GameObject LastButton;
    public GameObject NextButton;
    private void Awake()
    {
        ButtonParent = this.transform.parent.gameObject;
    }

    public void BrowseChildren() {
        ButtonParent.GetComponent<UIContainer>().GoInvisible();
        ButtonParent.GetComponent<UIContainer>().GoUp();
        childrenPanel.SetActive(true);
        childrenPanel.GetComponent<UIContainer>().GoVisible();
        childrenPanel.GetComponent<UIContainer>().GoUp();
        GameManager.currentButton = childrenPanel.transform.GetChild(0).gameObject;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
    }

    public void ReturnBack() {
        ButtonParent.GetComponent<UIContainer>().GoDown();
        ButtonParent.GetComponent<UIContainer>().GoInvisible();
        fatherPanel.SetActive(true);
        fatherPanel.GetComponent<UIContainer>().GoDown();
        fatherPanel.GetComponent<UIContainer>().GoVisible();
        GameManager.currentButton = fatherPanel.transform.GetChild(0).gameObject;
        EventSystem.current.SetSelectedGameObject(GameManager.currentButton);
    }
}
