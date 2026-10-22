// Class to store original data of UI elements
using UnityEngine.UI;

public class UIElementData
{
    public Graphic graphic; // The UI element (e.g., Image, Text) whose alpha value will be controlled
    public float originalAlpha; // The original alpha value of the UI element

    // Constructor to initialize the UIElementData with a graphic and its original alpha value
    public UIElementData(Graphic graphic, float originalAlpha)
    {
        this.graphic = graphic; // Assign the graphic element
        this.originalAlpha = originalAlpha; // Store the original alpha value
    }
}
