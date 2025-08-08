using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;


public class ReportGeneratorEditorWindow: EditorWindow
{

    private GameObject obj;
    public GUIStyle aiPromptStyle;
    string reportPath = "Assets/GAMER/Reporting/quality_report.csv";
    

    [MenuItem("AI Agents/Report Generator")]
    public static void ShowExample()
    {
        ReportGeneratorEditorWindow wnd = GetWindow<ReportGeneratorEditorWindow>();
        wnd.titleContent = new GUIContent("Report Generator");
    }

    public void OnGUI()
    {
        // Each editor window contains a root VisualElement object
        VisualElement root = rootVisualElement;

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Generate Report", GUILayout.MinWidth(80), GUILayout.MaxWidth(250)))
        {
            AiLogger.LogAiDataToCsv(reportPath);
        }
        EditorGUILayout.EndHorizontal();

    }

}

