using UnityEngine;
using System.IO;
using System.Collections.Generic;
using UnityEditor;

public class IOFunctions
{

    public static void ClearFile(string defaultMessage, string path)
    {
        File.WriteAllText(path, "");
        WriteString(defaultMessage, path);
    }

    public static void WriteString(string message, string path)
    {
        //Write some text to the test.txt file
        StreamWriter writer = new StreamWriter(path, true);
        writer.WriteLine(message);
        writer.Close();
    }

    public static string ReadFile(string path)
    {
        StreamReader reader = new StreamReader(path);
        string fileContents = reader.ReadToEnd();
        reader.Close();

        return fileContents;
    }

    public static List<string> FindAllFolders(string directoryPath)
    {
        List<string> folderNames = new List<string>();

        // Check if the provided directory exists to prevent errors.
        if (!Directory.Exists(directoryPath))
        {
            Debug.LogWarning($"Directory not found: {directoryPath}");
            return folderNames; // Return an empty list if the directory doesn't exist.
        }

        try
        {
            // Get all directories in the current path.
            // SearchOption.AllDirectories ensures a recursive search into subdirectories.
            string[] directories = Directory.GetDirectories(directoryPath, "*", SearchOption.AllDirectories);

            // Iterate through the found directory paths and add just the directory name to the list.
            foreach (string dirPath in directories)
            {
                // Path.GetFileName returns the last element of the path, which for a directory
                // is its name.
                folderNames.Add(Path.GetFileName(dirPath));
            }
        }
        catch (System.UnauthorizedAccessException ex)
        {
            Debug.LogError($"Access denied to directory: {directoryPath}. Error: {ex.Message}");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"An unexpected error occurred while searching for directories in {directoryPath}. Error: {ex.Message}");
        }

        return folderNames;
    }

    public static List<string> FindAllTxtFiles(string directoryPath)
    {
        List<string> txtFileNames = new List<string>();

        // Check if the provided directory exists to prevent errors.
        if (!Directory.Exists(directoryPath))
        {
            Debug.LogWarning($"Directory not found: {directoryPath}");
            return txtFileNames; // Return an empty list if the directory doesn't exist.
        }

        try
        {
            // Get all files in the current directory that end with ".txt".
            // SearchOption.AllDirectories ensures a recursive search.
            string[] files = Directory.GetFiles(directoryPath, "*.txt", SearchOption.AllDirectories);

            // Iterate through the found file paths and add just the file name to the list.
            foreach (string filePath in files)
            {
                txtFileNames.Add(Path.GetFileName(filePath));
            }
        }
        catch (System.UnauthorizedAccessException ex)
        {
            Debug.LogError($"Access denied to directory: {directoryPath}. Error: {ex.Message}");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"An unexpected error occurred while searching for files in {directoryPath}. Error: {ex.Message}");
        }

        return txtFileNames;
    }

    public static List<GameObject> FindAllPrefabsInFolder(string assetFolderPath)
    {
        List<GameObject> foundPrefabs = new List<GameObject>();

        // Ensure the path starts with "Assets/" and is a valid directory.
        if (!assetFolderPath.StartsWith("Assets/"))
        {
            Debug.LogError($"Invalid asset folder path: '{assetFolderPath}'. It must start with 'Assets/'.");
            return foundPrefabs;
        }

        // Use AssetDatabase to find assets.
        // Get all asset paths within the specified folder and its subfolders.
        // The filter "t:Prefab" limits the search to Prefab assets.
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { assetFolderPath });

        if (guids.Length == 0)
        {
            Debug.LogWarning($"No prefabs found in folder: {assetFolderPath} or folder does not exist.");
            return foundPrefabs;
        }

        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);

            if (prefab != null)
            {
                foundPrefabs.Add(prefab);
            }
        }

        Debug.Log($"Found {foundPrefabs.Count} prefabs in '{assetFolderPath}'.");
        return foundPrefabs;
    }
}
