using UnityEngine;
using System;
using System.Collections.Generic; // Required for Dictionary and List

// --- JSON Data Structures (Mirroring AI's Output) ---

// Main class to hold the entire level instructions response
[Serializable]
public class LevelInstructions
{
    public string level_name;
    public List<PlacementInstruction> placement_instructions;
}

// Class for a single prefab placement instruction
[Serializable]
public class PlacementInstruction
{
    public string prefab_id;
    public Vector3 position;       // Unity's Vector3 handles JSON {"x":f,"y":f,"z":f} directly
    public Vector3 rotation_euler; // Unity's Vector3 handles JSON {"x":f,"y":f,"z":f} directly
    public Vector3 scale;          // Unity's Vector3 handles JSON {"x":f,"y":f,"z":f} directly
    public string instance_id;
    public string parent_group_id; // Field to specify the parent group
}

// --- Level Instantiator Functionality ---

public static class LevelInstantiator
{
    /// <summary>
    /// Parses a JSON string containing AI-generated level instructions and
    /// instantiates the corresponding prefabs in the Unity scene,
    /// grouping them under parent GameObjects based on their 'parent_group_id'.
    /// </summary>
    /// <param name="aiResponseJson">The JSON string received from the AI.
    ///     This string MUST already be cleaned of markdown fences and comments by the calling function.</param>
    /// <param name="availablePrefabs">A Dictionary mapping prefab_id strings to Unity GameObject prefab assets.
    ///     This dictionary should be populated in your Unity scene (e.g., via a script)
    ///     with references to your actual prefab assets.</param>
    /// <param name="parentTransform">The Transform under which the root of the generated level should be parented.</param>
    /// <param name="promptUsed">The original prompt string that led to this AI response.</param>
    /// <returns>True if the level was successfully instantiated, false otherwise.</returns>
    public static bool InstantiateLevelFromAIResponse(string aiResponseJson, Dictionary<string, GameObject> availablePrefabs, Transform parentTransform, string promptUsed)
    {
        string rawAiResponse = aiResponseJson;
        if (string.IsNullOrEmpty(aiResponseJson))
        {
            Debug.LogError("Error: AI response JSON string is null or empty.");
            return false;
        }

        aiResponseJson = JsonHelperFunctions.CleanAIResponseJson(aiResponseJson);

        if (availablePrefabs == null || availablePrefabs.Count == 0)
        {
            Debug.LogError("Error: No available prefabs provided. Cannot instantiate level.");
            return false;
        }

        try
        {
            Debug.Log($"Attempting to parse JSON:\n{aiResponseJson}");

            LevelInstructions instructions = JsonUtility.FromJson<LevelInstructions>(aiResponseJson);

            if (instructions == null || instructions.placement_instructions == null)
            {
                Debug.LogError("Error: JsonUtility returned null or placement instructions are null after parsing. " +
                               "This often indicates a structural mismatch or unparseable content. " +
                               "Ensure JSON keys exactly match C# public field names and types.");
                return false;
            }

            Debug.Log($"Starting to instantiate level: {instructions.level_name} with {instructions.placement_instructions.Count} instructions.");

            // Create a main parent GameObject for the entire level
            GameObject levelRootParent = new GameObject(instructions.level_name);

            // Parent the root of the generated level under the provided parentTransform
            if (parentTransform != null)
            {
                levelRootParent.transform.SetParent(parentTransform);
            }
            else
            {
                Debug.LogWarning("No parentTransform provided for the generated level root. It will be placed at the scene root.");
            }

            // Add AiGeneratedObject component and set the prompt
            AiGeneratedObject aiGenObject = levelRootParent.AddComponent<AiGeneratedObject>();
            aiGenObject.SetPromptUsed(promptUsed);
            aiGenObject.SetResponse(rawAiResponse);

            // Dictionary to store parent GameObjects for each group type (e.g., "Mountains", "Trees")
            Dictionary<string, Transform> groupParents = new Dictionary<string, Transform>();

            foreach (var instruction in instructions.placement_instructions)
            {
                // Try to find the prefab in our dictionary
                if (availablePrefabs.TryGetValue(instruction.prefab_id, out GameObject prefabAsset))
                {
                    Transform currentParentTransform;

                    // Determine the parent group for this prefab
                    string groupID = string.IsNullOrEmpty(instruction.parent_group_id) ? "Ungrouped" : instruction.parent_group_id;

                    // Check if a parent GameObject for this group already exists
                    if (!groupParents.TryGetValue(groupID, out currentParentTransform))
                    {
                        // If not, create a new GameObject for this group
                        GameObject newGroupParent = new GameObject(groupID);
                        newGroupParent.transform.SetParent(levelRootParent.transform); // Parent under the main level root
                        currentParentTransform = newGroupParent.transform;
                        groupParents.Add(groupID, currentParentTransform); // Add to dictionary for future use
                        Debug.Log($"Created new group parent: {groupID}");
                    }

                    // Instantiate the prefab under the determined group parent
                    GameObject instance = GameObject.Instantiate(
                        prefabAsset,
                        instruction.position,
                        Quaternion.Euler(instruction.rotation_euler), // Convert Euler angles to Quaternion
                        currentParentTransform // Parent to the specific group container
                    );

                    // Apply scale
                    instance.transform.localScale = instruction.scale;

                    // Set the instance name for identification in the Hierarchy
                    instance.name = instruction.instance_id;

                    Debug.Log($"Instantiated '{instruction.prefab_id}' as '{instruction.instance_id}' under '{groupID}' at {instruction.position}");
                }
                else
                {
                    Debug.LogWarning($"Prefab with ID '{instruction.prefab_id}' not found in available prefabs. Skipping instantiation for this item.");
                }
            }

            Debug.Log($"Level '{instructions.level_name}' instantiation complete. Objects grouped under '{levelRootParent.name}'.");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"An unexpected error occurred during level instantiation: {ex.Message}\nFull JSON that caused error:\n{aiResponseJson}");
            return false;
        }
    }
}
