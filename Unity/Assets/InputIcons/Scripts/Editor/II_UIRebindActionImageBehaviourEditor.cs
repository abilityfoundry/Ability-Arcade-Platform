using UnityEngine;
using UnityEditor;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InputIcons
{
    [CustomEditor(typeof(II_UIRebindInputActionImageBehaviour))]
    public class II_UIRebindActionImageBehaviourEditor : Editor
    {
        private void OnEnable()
        {


        }

        public override void OnInspectorGUI()
        {

            II_UIRebindInputActionImageBehaviour rebindBehaviour = (II_UIRebindInputActionImageBehaviour)target;

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.LabelField("Binding", EditorStyles.boldLabel);
            rebindBehaviour.actionReference = (InputActionReference)EditorGUILayout.ObjectField("Action Reference", rebindBehaviour.actionReference, typeof(InputActionReference), false);
            if (rebindBehaviour.actionReference == null)
            {
                return;
            }

            rebindBehaviour.bindingSearchStrategy = (II_UIRebindInputActionImageBehaviour.BindingSearchStrategy)EditorGUILayout.EnumPopup("Search Binding By", rebindBehaviour.bindingSearchStrategy);

            if (rebindBehaviour.bindingSearchStrategy == II_UIRebindInputActionImageBehaviour.BindingSearchStrategy.BindingType)
            {
                rebindBehaviour.deviceType = (InputIconsUtility.DeviceType)EditorGUILayout.EnumPopup("Device", rebindBehaviour.deviceType);

                if (InputIconsUtility.ActionIsComposite(rebindBehaviour.actionReference.action))
                {
                    rebindBehaviour.bindingType = (InputIconsUtility.BindingType)EditorGUILayout.EnumPopup("Binding Type", rebindBehaviour.bindingType);
                }

                if (InputIconsManagerSO.GetKeyboardControlSchemeCountOfAction(rebindBehaviour.actionReference) > 1)
                {
                    if (rebindBehaviour.deviceType == InputIconsUtility.DeviceType.Auto || rebindBehaviour.deviceType == InputIconsUtility.DeviceType.KeyboardAndMouse)
                        rebindBehaviour.keyboardControlSchemeIndex = EditorGUILayout.IntSlider("Keyboard Control Scheme Index", rebindBehaviour.keyboardControlSchemeIndex, 0, InputIconsManagerSO.Instance.controlSchemeNames_Keyboard.Count - 1);
                }
                else
                    rebindBehaviour.keyboardControlSchemeIndex = 0;

                if (InputIconsManagerSO.GetGamepadControlSchemeCountOfAction(rebindBehaviour.actionReference) > 1)
                {
                    if (rebindBehaviour.deviceType == InputIconsUtility.DeviceType.Auto || rebindBehaviour.deviceType == InputIconsUtility.DeviceType.Gamepad)
                        rebindBehaviour.gamepadControlSchemeIndex = EditorGUILayout.IntSlider("Gamepad Control Scheme Index", rebindBehaviour.gamepadControlSchemeIndex, 0, InputIconsManagerSO.Instance.controlSchemeNames_Gamepad.Count - 1);
                    else
                        rebindBehaviour.gamepadControlSchemeIndex = 0;
                }
                rebindBehaviour.m_bindingIndex = EditorGUILayout.IntField("Binding ID In List", rebindBehaviour.m_bindingIndex);
            }
            else
            {
                rebindBehaviour.m_bindingIndex = EditorGUILayout.IntSlider("Binding ID In List", rebindBehaviour.m_bindingIndex, 0, rebindBehaviour.GetNumberOfAvailableBindings() - 1);
            }



            EditorGUILayout.Space(5);


            EditorGUILayout.LabelField("Rebinding", EditorStyles.boldLabel);
            rebindBehaviour.canBeRebound = EditorGUILayout.Toggle(new GUIContent("Allow Rebinding", "If disabled, this action can not be rebound, but will still be displayed."), rebindBehaviour.canBeRebound);

            if (InputIconsManagerSO.Instance.rebindBehaviour == InputIconsManagerSO.RebindBehaviour.OverrideExisting)
            {
                rebindBehaviour.ignoreOtherButtons = EditorGUILayout.Toggle(new GUIContent("Ignore Other Buttons", "If enabled, will not get unbound if another action gets assigned the same key."), rebindBehaviour.ignoreOtherButtons);
            }

            if (rebindBehaviour.canBeRebound)
            {
                rebindBehaviour.keyboardCancelKey = EditorGUILayout.TextField("Keyboard Cancel Key", rebindBehaviour.keyboardCancelKey);
                rebindBehaviour.gamepadCancelKey = EditorGUILayout.TextField("Gamepad Cancel Key", rebindBehaviour.gamepadCancelKey);
            }

            EditorGUILayout.Space(5);


            EditorGUILayout.LabelField("Display Texts", EditorStyles.boldLabel);
            if (rebindBehaviour.actionNameDisplayText)
            {
                rebindBehaviour.actionNameDisplayText.text = EditorGUILayout.TextField("Action Display Name", rebindBehaviour.actionNameDisplayText.text);
            }

            rebindBehaviour.actionNameDisplayText = (TextMeshProUGUI)EditorGUILayout.ObjectField("Action Name Display Text", rebindBehaviour.actionNameDisplayText, typeof(TextMeshProUGUI), true);

            rebindBehaviour.bindingDisplayImage = (Image)EditorGUILayout.ObjectField("Binding Name Display Image", rebindBehaviour.bindingDisplayImage, typeof(Image), true);


            EditorGUILayout.LabelField("Buttons", EditorStyles.boldLabel);
            rebindBehaviour.rebindButtonObject = (GameObject)EditorGUILayout.ObjectField("Rebind Button Object", rebindBehaviour.rebindButtonObject, typeof(GameObject), true);
            rebindBehaviour.resetButtonObject = (GameObject)EditorGUILayout.ObjectField("Reset Button Object", rebindBehaviour.resetButtonObject, typeof(GameObject), true);

            EditorGUILayout.LabelField("Display Object While Rebinding", EditorStyles.boldLabel);
            rebindBehaviour.listeningForInputObject = (GameObject)EditorGUILayout.ObjectField("Listening For Input Object", rebindBehaviour.listeningForInputObject, typeof(GameObject), true);

            EditorGUILayout.LabelField("Display Object If Binding Already Used", EditorStyles.boldLabel);
            rebindBehaviour.keyAlreadyUsedObject = (GameObject)EditorGUILayout.ObjectField("Binding Already Used Object", rebindBehaviour.keyAlreadyUsedObject, typeof(GameObject), true);

            InputIconsManagerSO manager = InputIconsManagerSO.Instance;
            manager.rebindBehaviour = (InputIconsManagerSO.RebindBehaviour)EditorGUILayout.EnumPopup(new GUIContent("Rebind Behavior (same for all Rebind Buttons)",
                    "Choose how to handle rebinding when the same binding already exists in the same action map."), manager.rebindBehaviour);


            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(rebindBehaviour.bindingDisplayImage);
                EditorUtility.SetDirty(rebindBehaviour.actionNameDisplayText);
                EditorUtility.SetDirty(rebindBehaviour);
                serializedObject.ApplyModifiedProperties();

                if (Application.isEditor)
                {
                    rebindBehaviour.UpdateBindingDisplay();
                    rebindBehaviour.OnValidate();
                    EditorUtility.SetDirty(target);
                }
            }


        }
    }
}
