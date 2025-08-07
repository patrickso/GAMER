using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class PrefabPlacementAiAssistant : AiAssistant
{

    string finalUserPromptPath = "Assets/PromptData/finalUserPrompt.txt";

    public string prefabLibraryPath = "Assets/AIPrefabLibrary";
    protected string prefabDefinitionsPath = "Assets/PromptData";

    string prefabDefinitionHeaderPath = "Assets/PromptData/prefabDefinitionHeader.txt";

    string lastPrefabCreationPromptPath = "Assets/PromptData/lastPrefabCreationPrompt.txt";
    string lastPrefabCreationResponsePath = "Assets/PromptData/lastPrefabCreationResponse.txt";

    Dictionary<string, string> prefabTypeToFilePath;

    public Texture2D inputImage;

    Dictionary<string, GameObject> nameToPrefabDict;

    public Transform parentTransform;

    public override void HandleAiResponse(string prompt, string response)
    {
        Dictionary<string, GameObject> nameToPrefabMap = GetNameToPrefabDict();

        LevelInstantiator.InstantiateLevelFromAIResponse(response, nameToPrefabMap, parentTransform, prompt);
    }

    public async void CreateFromPromptWithImage(string userInput)
    {
        Debug.Log("Create From Prompt With Image");
        string response = await chatGptRequester.GenerateContent(GetFullContext() + userInput, null);
        
            // This callback receives the response from Gemini
            Debug.Log("Received directly from ChatGPT: " + response);
            Dictionary<string, GameObject> nameToPrefabMap = GetNameToPrefabDict();

            LevelInstantiator.InstantiateLevelFromAIResponse(response, nameToPrefabMap, parentTransform, userInput);


    }

    public void ProcessPrefabs()
    {

        ProcessAIPrefabLibrary();
        EstablishContext();
    }


    public override void EstablishContext()
    {
        string headerDescription = IOFunctions.ReadFile(assistantHeaderPrompt);

        string prefabContext = "";

        foreach (string prefabType in prefabTypeToFilePath.Keys)
        {
            prefabContext += IOFunctions.ReadFile(prefabTypeToFilePath[prefabType]);

            prefabContext += IOFunctions.ReadFile(prefabDefinitionsPath + "/" + prefabType);

        }

        string finalUserPrompt = IOFunctions.ReadFile(finalUserPromptPath);

        string context = headerDescription + prefabContext + finalUserPrompt;

        base.SetContext(context);
    }

    public List<string> GetPrefabTypes()
    {
        return prefabTypeToFilePath.Keys.ToList();
    }

    public void PopulateNameToPrefabDict(List<GameObject> prefabs)
    {
        if (nameToPrefabDict == null)
        {
            nameToPrefabDict = new Dictionary<string, GameObject>();
        }

        foreach (GameObject prefab in prefabs)
        {
            if (!nameToPrefabDict.ContainsKey(prefab.name))
            {
                nameToPrefabDict.Add(prefab.name, prefab);
            }
        }
    }

    public Dictionary<string, GameObject> GetNameToPrefabDict()
    {
        return nameToPrefabDict;
    }



    public void ProcessAIPrefabLibrary()
    {
        ClearPrefabDict();

        prefabTypeToFilePath = new Dictionary<string, string>();

        Debug.Log($"Starting processing of: {prefabLibraryPath}");

        // 1. Validate the root folder exists.
        // Directory.Exists works with both absolute and Assets/ relative paths for folders within the project.
        if (!Directory.Exists(prefabLibraryPath))
        {
            Debug.LogError($"The root folder '{prefabLibraryPath}' does not exist in your project. " +
                           $"Please create it (e.g., 'Assets/AIPrefabLibrary').");
            return;
        }

        // 2. Get all immediate subfolders within the AIPREFAB_ROOT_FOLDER.
        // Directory.GetDirectories returns full paths to the directories.
        string[] subfolders = Directory.GetDirectories(prefabLibraryPath, "*", SearchOption.TopDirectoryOnly);

        if (subfolders.Length == 0)
        {
            Debug.LogWarning($"No subfolders found directly under '{prefabLibraryPath}'.");
            return;
        }

        foreach (string subfolderPath in subfolders)
        {
            Debug.Log($"-- Processing subfolder: {subfolderPath} --");

            // 3. Find the first .txt file in the current subfolder.
            // Directory.GetFiles returns full paths. FirstOrDefault() gets the first one or null if none.
            string firstTxtFilePath = Directory.GetFiles(subfolderPath, "*.txt", SearchOption.TopDirectoryOnly)
                                             .FirstOrDefault();

            if (string.IsNullOrEmpty(firstTxtFilePath))
            {
                Debug.LogWarning($"No .txt file found in '{subfolderPath}'. Skipping prefab processing for this folder.");
                continue; // Move to the next subfolder
            }
            string fileName = Path.GetFileName(firstTxtFilePath);

            Debug.Log($"   Found first .txt file: {Path.GetFileName(firstTxtFilePath)} (Full Path: {firstTxtFilePath})");

            // 4. Find all prefabs in the current subfolder.
            // AssetGameObjectFinder.FindAllPrefabsInFolder expects an Assets/ relative path.
            // We need to convert the absolute subfolderPath to its Assets/ relative equivalent.
            // Application.dataPath gives the absolute path to the Assets folder.
            string relativeSubfolderPathForAssets = subfolderPath.Replace(Application.dataPath, "Assets");
            List<GameObject> containedPrefabs = IOFunctions.FindAllPrefabsInFolder(relativeSubfolderPathForAssets);
            Debug.Log("Contained Prefabs: " + containedPrefabs);
            foreach (GameObject prefab in containedPrefabs)
            {
                Debug.Log("Prefab: " + prefab.name);
            }
            prefabTypeToFilePath.Add(fileName, firstTxtFilePath);
            // 5. Call PopulatePrefabFile with the gathered information.
            PopulatePrefabFile(prefabDefinitionsPath + "/" + fileName, containedPrefabs);
            PopulateNameToPrefabDict(containedPrefabs);
        }

        Debug.Log("Finished processing AIPrefabLibrary.");
    }

    public void ClearPrefabDict()
    {
        nameToPrefabDict = new Dictionary<string, GameObject>();
    }

    public void PopulatePrefabFile(string path, List<GameObject> prefabs)
    {
        IOFunctions.ClearFile("", path);

        foreach (GameObject prefab in prefabs)
        {
            string prefabJson = PrefabExporter.GetPrefabJsonRepresentation(prefab);
            IOFunctions.WriteString(prefabJson, path);
        }
    }

    public async void CreatePrefabContextPrompt(string prefabTypeName, string prompt)
    {
        string prefabDefinitionHeader = IOFunctions.ReadFile(prefabDefinitionHeaderPath);

        string fullPrompt = prefabDefinitionHeader + "Prefab type name: " + prefabTypeName + " \n" + prompt;

        IOFunctions.ClearFile(fullPrompt, lastPrefabCreationPromptPath);

        string response = "";
        switch (service)
        {
            case AiServices.CHATGPT:
                response = await chatGptRequester.GenerateContent(fullPrompt, null); 
                    CreatePrefabDirectory(prefabTypeName, response);
                    IOFunctions.ClearFile(response, lastPrefabCreationResponsePath);
                break;
            case AiServices.GEMINI:
                response = await geminiRequester.GenerateContent(fullPrompt, null); 
                    CreatePrefabDirectory(prefabTypeName, response);
                    IOFunctions.ClearFile(response, lastPrefabCreationResponsePath);
                break;
            case AiServices.MANUAL:
                 response = IOFunctions.ReadFile(manualResponsePath);

                break;
        }

        CreatePrefabDirectory(prefabTypeName, response);
        IOFunctions.ClearFile(response, lastPrefabCreationResponsePath);
    }

    private void CreatePrefabDirectory(string prefabTypeName, string context)
    {
        string directoryPath = prefabLibraryPath + "/" + prefabTypeName;
        if (!Directory.Exists(directoryPath))
        {
            Directory.CreateDirectory(directoryPath);
        }
        string filePath = directoryPath + "/" + prefabTypeName + ".txt";
        IOFunctions.ClearFile(context, filePath);
    }

}