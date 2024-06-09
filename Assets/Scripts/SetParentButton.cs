using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SetParentButton : MonoBehaviour
{
    public AACSideOptionButton Send, Cancel;

    public void SetParent(GameObject parentObject) {

        Send.parentButton = parentObject;
        Cancel.parentButton = parentObject;
    }
}
