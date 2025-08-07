using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;


public class LightingAiAssistantEditorWindow: EditorWindow
{

    private GameObject obj;
    public LightingAiAssistant assistant;
    public GUIStyle aiPromptStyle;
    string aiPrompt;

    int numberOfRequests = 1;

    [MenuItem("AI Agents/Lighting Assistant")]
    public static void ShowExample()
    {
        LightingAiAssistantEditorWindow wnd = GetWindow<LightingAiAssistantEditorWindow>();
        wnd.titleContent = new GUIContent("Lighting Assistant");
    }

    public void OnGUI()
    {
        // Each editor window contains a root VisualElement object
        VisualElement root = rootVisualElement;

        // AI Prompt

        EditorGUILayout.BeginHorizontal();

        EditorStyles.textField.wordWrap = true;
        aiPrompt = EditorGUILayout.TextArea(aiPrompt, GUILayout.MinWidth(80), GUILayout.MaxWidth(250), GUILayout.MinHeight(30), GUILayout.MaxHeight(80));
        EditorGUILayout.EndHorizontal();


        EditorGUILayout.BeginHorizontal();
        for (int i = 0; i< numberOfRequests; i++)
        {
            if (GUILayout.Button("Generate Lighting", GUILayout.MinWidth(80), GUILayout.MaxWidth(250)))
            {
                Debug.Log("Generate Lighting");
                assistant.CreateFromPrompt(aiPrompt);
            }
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

        numberOfRequests = EditorGUILayout.IntField("Number of requests:", numberOfRequests);



    }

}
