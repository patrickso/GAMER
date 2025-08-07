using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;


public class WorldBuildingAiAgentEditorWindow: EditorWindow
{

    private GameObject obj;
    public WorldBuildingAiAgent agent;
    public GUIStyle aiPromptStyle;
    string aiPrompt;
    Texture2D referenceImage;

    int numberOfRequests = 1;

    [MenuItem("AI Agents/World Building Agent")]
    public static void ShowExample()
    {
        WorldBuildingAiAgentEditorWindow wnd = GetWindow<WorldBuildingAiAgentEditorWindow>();
        wnd.titleContent = new GUIContent("World Building Agent");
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
        referenceImage = (Texture2D)EditorGUILayout.ObjectField("Reference Image", referenceImage, typeof(Texture2D), false);
        EditorGUILayout.EndHorizontal();


        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Build World", GUILayout.MinWidth(80), GUILayout.MaxWidth(250)))
        {
            if (referenceImage == null){
                agent.CreateFromPrompt(aiPrompt);
            } else {
                agent.CreateFromPromptWithImage(aiPrompt, referenceImage);
            }
        }
        EditorGUILayout.EndHorizontal();

    }

}
