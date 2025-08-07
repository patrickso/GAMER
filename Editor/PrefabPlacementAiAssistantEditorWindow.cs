using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;

public class PrefabPlacementAiAssistantEditorWindow: EditorWindow
{
    private GameObject obj;
    public PrefabPlacementAiAssistant assistant;
    public GUIStyle aiPromptStyle;
    string aiPrompt;
    string prefabName;
    string prefabContext;
    int tab;

    bool useImageToggle;

    Rect buttonRect;

    int numberOfRequests = 1;

    [MenuItem("AI Agents/Prefab Placement Assistant")]
    public static void ShowExample()
    {
        PrefabPlacementAiAssistantEditorWindow wnd = GetWindow<PrefabPlacementAiAssistantEditorWindow>();
        wnd.titleContent = new GUIContent("Prefab Placement Assistant");
    }

    public void OnGUI()
    {
        // Each editor window contains a root VisualElement object
        VisualElement root = rootVisualElement;

        tab = GUILayout.Toolbar(tab, new string[] { "Scene Builder", "Prefab Definition" });

        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

        switch (tab)
        {
            case 0:

                // AI Prompt

                EditorGUILayout.BeginHorizontal();

                EditorStyles.textField.wordWrap = true;
                aiPrompt = EditorGUILayout.TextArea(aiPrompt, GUILayout.MinWidth(80), GUILayout.MaxWidth(250), GUILayout.MinHeight(30), GUILayout.MaxHeight(80));
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Generate Scene", GUILayout.MinWidth(80), GUILayout.MaxWidth(250)))
                {
                    assistant.ProcessPrefabs();
                    for (int i = 0; i < numberOfRequests; i++)
                    {
                        if (useImageToggle)
                        {
                            Debug.Log("Using Image");
                            assistant.CreateFromPromptWithImage(aiPrompt);

                        }
                        else
                        {
                            Debug.Log("Not using image");
                            assistant.CreateFromPrompt(aiPrompt);
                        }
                    }
                }

                useImageToggle = GUILayout.Toggle(useImageToggle, "Use reference Image?");

                EditorGUILayout.EndHorizontal();

                EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Load Last Prompt", GUILayout.MinWidth(80), GUILayout.MaxWidth(250)))
                {
                    aiPrompt = assistant.GetLastPrompt();
                }
                EditorGUILayout.EndHorizontal();
                break;
            case 1:
                EditorGUILayout.BeginHorizontal();
                EditorStyles.textField.wordWrap = true;
                prefabName = EditorGUILayout.TextArea(prefabName, GUILayout.MinWidth(60), GUILayout.MaxWidth(100), GUILayout.MinHeight(20), GUILayout.MaxHeight(20));
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.BeginHorizontal();
                EditorStyles.textField.wordWrap = true;
                prefabContext = EditorGUILayout.TextArea(prefabContext, GUILayout.MinWidth(80), GUILayout.MaxWidth(250), GUILayout.MinHeight(30), GUILayout.MaxHeight(250));
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Create Prefab Type", GUILayout.MinWidth(80), GUILayout.MaxWidth(250)))
                {
                    assistant.CreatePrefabContextPrompt(prefabName, prefabContext);
                }
                EditorGUILayout.EndHorizontal();
                break;
        }

        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

        numberOfRequests = EditorGUILayout.IntField("Number of requests:", numberOfRequests);



    }
}
