using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;


public class SkyboxAiAssistantEditorWindow: EditorWindow
{

    private GameObject obj;
    public SkyboxAiAssistant assistant;
    public GUIStyle aiPromptStyle;
    string aiPrompt;

    int numberOfRequests = 1;

    [MenuItem("AI Agents/Skybox Assistant")]
    public static void ShowExample()
    {
        SkyboxAiAssistantEditorWindow wnd = GetWindow<SkyboxAiAssistantEditorWindow>();
        wnd.titleContent = new GUIContent("Skybox Assistant");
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
        if (GUILayout.Button("Generate Skybox", GUILayout.MinWidth(80), GUILayout.MaxWidth(250)))
        {
            assistant.CreateFromPrompt(aiPrompt);
        }
        EditorGUILayout.EndHorizontal();

    }

}