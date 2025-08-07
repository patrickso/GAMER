using UnityEngine;
using System;
using System.Collections.Generic;

// --- JSON Data Structures (Mirroring AI's Output) ---

// Main class to hold the entire lighting instructions response
[Serializable]
public class LightingSceneInstructions
{
    public string lighting_scene_name;
    public List<LightInstruction> light_instructions;
}

// Class for a single light creation instruction
[Serializable]
public class LightInstruction
{
    public string light_id;
    public string type; // "Directional", "Point", "Spot"
    public Vector3 position;
    public Vector3 rotation_euler;
    public JsonColor color; // Custom class for RGBA
    public float intensity;
    public float? range; // Nullable float for optional range
    public float? spot_angle; // Nullable float for optional spot angle
    public string shadow_type; // "None", "Hard", "Soft"
    public float shadow_strength;
    public string render_mode; // "Realtime", "Mixed", "Baked"
    public string culling_mask; // Comma-separated layer names
    public float? bounce_intensity; // Nullable float for optional bounce intensity
}

// Custom JsonColor class to match the AI's RGBA output (0.0-1.0)
[Serializable]
public class JsonColor
{
    public float r;
    public float g;
    public float b;
    public float a;

    public Color ToUnityColor()
    {
        return new Color(r, g, b, a);
    }
}

// --- Lighting Instantiator Functionality ---

public static class LightingInstantiator
{
    /// <summary>
    /// Parses a JSON string containing AI-generated lighting instructions and
    /// creates and configures Light GameObjects in the Unity scene.
    /// </summary>
    /// <param name="aiResponseJson">The JSON string received from the AI.</param>
    /// <returns>True if the lighting was successfully created, false otherwise.</returns>
    public static bool CreateLightsFromAIResponse(string aiResponseJson)
    {
        if (string.IsNullOrEmpty(aiResponseJson))
        {
            Debug.LogError("Error: AI lighting response JSON string is null or empty.");
            return false;
        }

        try
        {
            // Log the raw JSON string being parsed for debugging purposes
            Debug.Log($"Attempting to parse lighting JSON:\n{aiResponseJson}");

            if (aiResponseJson.StartsWith("```json"))
            {
                aiResponseJson = aiResponseJson.Substring(7, aiResponseJson.Length - 10);
            }

            // Deserialize the JSON string into our LightingSceneInstructions data structure
            LightingSceneInstructions instructions = JsonUtility.FromJson<LightingSceneInstructions>(aiResponseJson);

            if (instructions == null || instructions.light_instructions == null)
            {
                Debug.LogError("Error: JsonUtility returned null or light instructions are null after parsing. " +
                               "Ensure JSON keys exactly match C# public field names and types.");
                return false;
            }

            Debug.Log($"Starting to create lighting scene: {instructions.lighting_scene_name} with {instructions.light_instructions.Count} lights.");

            // Create a parent GameObject to keep the instantiated lights organized
            GameObject lightingParent = new GameObject(instructions.lighting_scene_name + "_Lights");

            foreach (var instruction in instructions.light_instructions)
            {
                // Create a new GameObject for each light
                GameObject lightGameObject = new GameObject(instruction.light_id);
                lightGameObject.transform.SetParent(lightingParent.transform); // Parent to the lighting container

                // Add the Light component
                Light unityLight = lightGameObject.AddComponent<Light>();

                // --- Set Transform Data ---
                lightGameObject.transform.position = instruction.position;
                lightGameObject.transform.rotation = Quaternion.Euler(instruction.rotation_euler);

                // --- Set Light Properties ---
                unityLight.color = instruction.color.ToUnityColor();
                unityLight.intensity = instruction.intensity;

                // Set Light Type
                switch (instruction.type)
                {
                    case "Directional":
                        unityLight.type = LightType.Directional;
                        break;
                    case "Point":
                        unityLight.type = LightType.Point;
                        if (instruction.range.HasValue)
                        {
                            unityLight.range = instruction.range.Value;
                        }
                        else
                        {
                            Debug.LogWarning($"Point light '{instruction.light_id}' has no 'range' specified. Using default.");
                        }
                        break;
                    case "Spot":
                        unityLight.type = LightType.Spot;
                        if (instruction.range.HasValue)
                        {
                            unityLight.range = instruction.range.Value;
                        }
                        else
                        {
                            Debug.LogWarning($"Spot light '{instruction.light_id}' has no 'range' specified. Using default.");
                        }
                        if (instruction.spot_angle.HasValue)
                        {
                            unityLight.spotAngle = instruction.spot_angle.Value;
                        }
                        else
                        {
                            Debug.LogWarning($"Spot light '{instruction.light_id}' has no 'spot_angle' specified. Using default.");
                        }
                        break;
                    default:
                        Debug.LogWarning($"Unsupported light type '{instruction.type}' for light '{instruction.light_id}'. Defaulting to Point light.");
                        unityLight.type = LightType.Point;
                        break;
                }

                // Set Shadows
                switch (instruction.shadow_type)
                {
                    case "None":
                        unityLight.shadows = LightShadows.None;
                        break;
                    case "Hard":
                        unityLight.shadows = LightShadows.Hard;
                        break;
                    case "Soft":
                        unityLight.shadows = LightShadows.Soft;
                        break;
                    default:
                        Debug.LogWarning($"Unsupported shadow type '{instruction.shadow_type}' for light '{instruction.light_id}'. Defaulting to Hard shadows.");
                        unityLight.shadows = LightShadows.Hard;
                        break;
                }
                unityLight.shadowStrength = instruction.shadow_strength;

                // Set Render Mode
                switch (instruction.render_mode)
                {
                    case "Realtime":
                        unityLight.renderMode = LightRenderMode.ForcePixel; // Equivalent to Realtime
                        break;
                    case "Mixed":
                        unityLight.renderMode = LightRenderMode.ForceVertex; // Equivalent to Mixed
                        break;
                    case "Baked":
                        unityLight.renderMode = LightRenderMode.ForcePixel; // Note: Baked lights are usually set at editor time
                                                                            // and require a baking process. Runtime creation of
                                                                            // 'baked' lights will behave as realtime unless baked.
                        break;
                    default:
                        Debug.LogWarning($"Unsupported render mode '{instruction.render_mode}' for light '{instruction.light_id}'. Defaulting to Realtime.");
                        unityLight.renderMode = LightRenderMode.ForcePixel;
                        break;
                }

                // Set Culling Mask (optional)
                if (!string.IsNullOrEmpty(instruction.culling_mask))
                {
                    int mask = 0;
                    string[] layerNames = instruction.culling_mask.Split(',');
                    foreach (string layerName in layerNames)
                    {
                        int layer = LayerMask.NameToLayer(layerName.Trim());
                        if (layer != -1) // -1 means layer not found
                        {
                            mask |= (1 << layer);
                        }
                        else
                        {
                            Debug.LogWarning($"Layer '{layerName.Trim()}' not found for light '{instruction.light_id}'. Skipping this layer in culling mask.");
                        }
                    }
                    unityLight.cullingMask = mask;
                }

                // Set Bounce Intensity (optional)
                if (instruction.bounce_intensity.HasValue)
                {
                    unityLight.bounceIntensity = instruction.bounce_intensity.Value;
                }

                Debug.Log($"Created light '{instruction.light_id}' of type {unityLight.type} at {instruction.position} with intensity {unityLight.intensity}");
            }

            Debug.Log($"Lighting scene '{instructions.lighting_scene_name}' creation complete.");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"An unexpected error occurred during lighting creation: {ex.Message}\nFull JSON: {aiResponseJson}");
            return false;
        }
    }
}

// --- Example Usage (Attach this script to an Empty GameObject in your scene) ---
/*
public class LightingManager : MonoBehaviour
{
    [TextArea(5, 20)] // Makes the string field multi-line in Inspector
    public string testAILightingResponse = @"
{
  ""lighting_scene_name"": ""DungeonLighting"",
  ""light_instructions"": [
    {
      ""light_id"": ""main_directional_sun"",
      ""type"": ""Directional"",
      ""position"": { ""x"": 0.0, ""y"": 100.0, ""z"": 0.0 },
      ""rotation_euler"": { ""x"": 50.0, ""y"": -30.0, ""z"": 0.0 },
      ""color"": { ""r"": 1.0, ""g"": 0.95, ""b"": 0.8, ""a"": 1.0 },
      ""intensity"": 1.0,
      ""shadow_type"": ""Soft"",
      ""shadow_strength"": 0.8,
      ""render_mode"": ""Realtime"",
      ""culling_mask"": ""Default,Environment""
    },
    {
      ""light_id"": ""torch_entrance_01"",
      ""type"": ""Point"",
      ""position"": { ""x"": -5.0, ""y"": 2.0, ""z"": 10.0 },
      ""rotation_euler"": { ""x"": 0.0, ""y"": 0.0, ""z"": 0.0 },
      ""color"": { ""r"": 1.0, ""g"": 0.5, ""b"": 0.0, ""a"": 1.0 },
      ""intensity"": 1.5,
      ""range"": 15.0,
      ""shadow_type"": ""Hard"",
      ""shadow_strength"": 1.0,
      ""render_mode"": ""Realtime""
    },
    {
      ""light_id"": ""spotlight_altar"",
      ""type"": ""Spot"",
      ""position"": { ""x"": 0.0, ""y"": 8.0, ""z"": 0.0 },
      ""rotation_euler"": { ""x"": 90.0, ""y"": 0.0, ""z"": 0.0 },
      ""color"": { ""r"": 0.8, ""g"": 0.8, ""b"": 1.0, ""a"": 1.0 },
      ""intensity"": 2.0,
      ""range"": 25.0,
      ""spot_angle"": 40.0,
      ""shadow_type"": ""Soft"",
      ""shadow_strength"": 0.7,
      ""render_mode"": ""Realtime"",
      ""culling_mask"": ""Default""
    }
  ]
}
";

    void Start()
    {
        // For testing, call it directly with the test JSON
        // Ensure the JSON string is clean (no markdown fences or comments)
        LightingInstantiator.CreateLightsFromAIResponse(testAILightingResponse);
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
