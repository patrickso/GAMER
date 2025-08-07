using UnityEngine;
using System;
using System.Collections.Generic;

// --- JSON Data Structures (Mirroring Master Orchestrator AI's Output) ---

// This class defines the structure of the JSON response from the Master Scene Orchestrator AI.
// It will contain the individual prompts for each specialized AI agent.
[Serializable]
public class SceneOrchestrationPrompts
{
    // These field names MUST exactly match the keys in the AI's JSON output.
    public string prefab_placement_prompt;
    public string lighting_prompt;
    public string skybox_prompt;
    // Add more fields here as you introduce more specialized AI tools
    // public string terrain_generation_prompt;
    // public string audio_design_prompt;
}

// --- Parser Functionality ---

public static class OrchestratorResponseParser
{
    /// <summary>
    /// Parses a JSON string received from the Master Scene Orchestrator AI
    /// into a structured C# object containing prompts for other AI agents.
    /// </summary>
    /// <param name="aiResponseJson">The JSON string received from the Master Scene Orchestrator AI.</param>
    /// <returns>A SceneOrchestrationPrompts object if parsing is successful, otherwise null.</returns>
    public static SceneOrchestrationPrompts ParseOrchestratorResponse(string aiResponseJson)
    {
        if (string.IsNullOrEmpty(aiResponseJson))
        {
            Debug.LogError("Error: Master Orchestrator AI response JSON string is null or empty.");
            return null;
        }

        try
        {
            // Log the raw JSON string being parsed for debugging purposes
            Debug.Log($"Attempting to parse Master Orchestrator JSON:\n{aiResponseJson}");

            if (aiResponseJson.StartsWith("```json"))
            {
                aiResponseJson = aiResponseJson.Substring(7, aiResponseJson.Length - 10);
            }

            // Deserialize the JSON string into our SceneOrchestrationPrompts data structure
            SceneOrchestrationPrompts prompts = JsonUtility.FromJson<SceneOrchestrationPrompts>(aiResponseJson);

            if (prompts == null)
            {
                Debug.LogError("Error: JsonUtility returned null after parsing Master Orchestrator JSON. " +
                               "This often indicates a structural mismatch or unparseable content. " +
                               "Ensure JSON keys exactly match C# public field names and types.");
                return null;
            }

            Debug.Log("Master Orchestrator JSON parsed successfully.");
            return prompts;
        }
        catch (Exception ex)
        {
            Debug.LogError($"An unexpected error occurred during Master Orchestrator JSON parsing: {ex.Message}\nFull JSON that caused error:\n{aiResponseJson}");
            return null;
        }
    }
}

// --- Example Usage (Attach this script to an Empty GameObject in your scene) ---
/*
public class MasterOrchestratorManager : MonoBehaviour
{
    [TextArea(10, 30)] // Makes the string field multi-line in Inspector
    public string testMasterOrchestratorResponse = @"
{
  ""prefab_placement_prompt"": ""Create a dense forest scene with a winding path leading to a small clearing. Use varied tree types and ensure the path is clear for player movement."",
  ""lighting_prompt"": ""Simulate a late afternoon setting with warm, directional sunlight filtering through the trees. Create soft, elongated shadows and add subtle volumetric light effects."",
  ""skybox_prompt"": ""Generate a procedural skybox representing a clear, late afternoon sky with a low sun disk and a warm, golden tint. Ground color should be earthy tones."",
  // ""terrain_generation_prompt"": ""Generate rolling hills with gentle slopes and a small river flowing through the clearing."" // Example for future tool
}
";

    void Start()
    {
        // For testing, call it directly with the test JSON
        // Ensure the JSON string is clean (no markdown fences or comments)
        SceneOrchestrationPrompts prompts = OrchestratorResponseParser.ParseOrchestratorResponse(testMasterOrchestratorResponse);

        if (prompts != null)
        {
            Debug.Log("--- Generated Prompts ---");
            Debug.Log($"Prefab Placement Prompt: {prompts.prefab_placement_prompt}");
            Debug.Log($"Lighting Prompt: {prompts.lighting_prompt}");
            Debug.Log($"Skybox Prompt: {prompts.skybox_prompt}");

            // In a real scenario, you would now pass these strings to your other AI agents' APIs
            // Example:
            // yourPrefabAIClient.SendPrompt(prompts.prefab_placement_prompt);
            // yourLightingAIClient.SendPrompt(prompts.lighting_prompt);
            // yourSkyboxAIClient.SendPrompt(prompts.skybox_prompt);
        }
    }

    // Helper to clean JSON from markdown fences (if you copy-paste from AI directly)
    private string CleanAIResponseJson(string rawJson)
    {
        if (string.IsNullOrEmpty(rawJson)) return rawJson;
        string cleanedJson = rawJson.Trim();
        if (cleanedJson.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
        {
            cleanedJson = cleanedJson.Substring("```json".Length);
        }
        if (cleanedJson.EndsWith("```"))
        {
            cleanedJson = cleanedJson.Substring(0, cleanedJson.Length - "```".Length);
        }
        return cleanedJson.Trim();
    }
}
*/
