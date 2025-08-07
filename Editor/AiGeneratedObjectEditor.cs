using UnityEngine;

using UnityEditor;
using UnityEngine;
using System.Collections;

[CustomEditor(typeof(AiGeneratedObject))]
public class AiGeneratedObjectEditor : Editor
{
    private GameObject obj;
    private AiGeneratedObject aiGeneratedObject;
    public GUIStyle aiPromptStyle;

    Rect buttonRect;

    void OnEnable()
    {
        obj = Selection.activeGameObject;
        aiGeneratedObject = obj.GetComponent<AiGeneratedObject>();
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();


        // AI Prompt

        EditorGUILayout.BeginHorizontal();

        EditorStyles.textField.wordWrap = true;
        EditorGUILayout.TextArea(aiGeneratedObject.GetPromptUsed(), GUILayout.MinWidth(80), GUILayout.MaxWidth(400), GUILayout.MinHeight(30), GUILayout.MaxHeight(200));
        EditorGUILayout.EndHorizontal();
    }
}