using UnityEngine;
using System;
using System.Collections.Generic;

// --- JSON Data Structures (Mirroring AI's Output for Skybox) ---

[Serializable]
public class JsonSkyboxData
{
    public string skybox_name;
    public string type; // "Procedural", "Cubemap"
    public JsonProceduralSkyboxProperties procedural_properties;
    public JsonCubemapSkyboxProperties cubemap_properties;
}

[Serializable]
public class JsonProceduralSkyboxProperties
{
    public string sun_disk; // "None", "Simple", "HighQuality"
    public float atmosphere_thickness; // 0.0-5.0
    public JsonStringColor sky_tint; // RGBA color (0.0-1.0)
    public JsonStringColor ground_color; // RGBA color (0.0-1.0)
    public float exposure; // 0.0-8.0
}

[Serializable]
public class JsonCubemapSkyboxProperties
{
    public string cubemap_asset_path; // Path to a Cubemap asset in Resources (e.g., "Skyboxes/MyCubemap")
    public JsonStringColor tint_color; // RGBA color (0.0-1.0)
    public float exposure;
    public float rotation; // Y-axis rotation in degrees
}

// Re-using the JsonColor from the lighting script for consistency
[Serializable]
public class JsonStringColor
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

// --- Skybox Creator Functionality ---

public static class SkyboxCreator
{
    /// <summary>
    /// Creates and applies a Skybox Material based on AI-generated JSON instructions.
    /// Supports Unity's "Skybox/Procedural" and "Skybox/Cubemap" shaders.
    /// For "Cubemap" type, the Cubemap asset must be located in a Resources folder.
    /// </summary>
    /// <param name="aiResponseJson">The JSON string received from the AI describing the skybox.</param>
    /// <returns>True if the skybox was successfully created and applied, false otherwise.</returns>
    public static bool CreateSkyboxFromAIResponse(string aiResponseJson)
    {
        if (string.IsNullOrEmpty(aiResponseJson))
        {
            Debug.LogError("Error: AI skybox response JSON string is null or empty.");
            return false;
        }

        try
        {
            Debug.Log($"Attempting to parse skybox JSON:\n{aiResponseJson}");

            if (aiResponseJson.StartsWith("```json"))
            {
                aiResponseJson = aiResponseJson.Substring(7, aiResponseJson.Length - 10);
            }

            JsonSkyboxData skyboxData = JsonUtility.FromJson<JsonSkyboxData>(aiResponseJson);

            if (skyboxData == null)
            {
                Debug.LogError("Error: JsonUtility returned null after parsing skybox JSON. " +
                               "Ensure JSON keys exactly match C# public field names and types.");
                return false;
            }

            Material skyboxMaterial = null;

            switch (skyboxData.type)
            {
                case "Procedural":
                    if (skyboxData.procedural_properties == null)
                    {
                        Debug.LogError("Error: 'procedural_properties' are missing for Procedural skybox type.");
                        return false;
                    }
                    skyboxMaterial = CreateProceduralSkybox(skyboxData.procedural_properties);
                    break;

                case "Cubemap":
                    if (skyboxData.cubemap_properties == null)
                    {
                        Debug.LogError("Error: 'cubemap_properties' are missing for Cubemap skybox type.");
                        return false;
                    }
                    skyboxMaterial = CreateCubemapSkybox(skyboxData.cubemap_properties);
                    break;

                default:
                    Debug.LogError($"Unsupported skybox type '{skyboxData.type}'. Only 'Procedural' and 'Cubemap' are supported.");
                    return false;
            }

            if (skyboxMaterial != null)
            {
                skyboxMaterial.name = skyboxData.skybox_name + "_Material";
                RenderSettings.skybox = skyboxMaterial;
                Debug.Log($"Successfully created and applied skybox '{skyboxMaterial.name}' of type '{skyboxData.type}'.");
                return true;
            }
            else
            {
                Debug.LogError($"Failed to create skybox material for type '{skyboxData.type}'.");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"An unexpected error occurred during skybox creation: {ex.Message}\nFull JSON: {aiResponseJson}");
            return false;
        }
    }

    /// <summary>
    /// Creates a new Material using the "Skybox/Procedural" shader and applies properties.
    /// </summary>
    private static Material CreateProceduralSkybox(JsonProceduralSkyboxProperties props)
    {
        Material mat = new Material(Shader.Find("Skybox/Procedural"));
        if (mat == null)
        {
            Debug.LogError("Failed to find 'Skybox/Procedural' shader. Make sure it's included in your project.");
            return null;
        }

        // Set Sun Disk type
        switch (props.sun_disk)
        {
            case "None":
                mat.SetFloat("_SunDisk", 0);
                break;
            case "Simple":
                mat.SetFloat("_SunDisk", 1);
                break;
            case "HighQuality":
                mat.SetFloat("_SunDisk", 2);
                break;
            default:
                Debug.LogWarning($"Unknown sun_disk type '{props.sun_disk}'. Defaulting to 'Simple'.");
                mat.SetFloat("_SunDisk", 1);
                break;
        }

        mat.SetFloat("_AtmosphereThickness", props.atmosphere_thickness);
        mat.SetColor("_SkyTint", props.sky_tint.ToUnityColor());
        mat.SetColor("_GroundColor", props.ground_color.ToUnityColor());
        mat.SetFloat("_Exposure", props.exposure);

        return mat;
    }

    /// <summary>
    /// Creates a new Material using the "Skybox/Cubemap" shader and applies properties.
    /// Loads the Cubemap from Resources.
    /// </summary>
    private static Material CreateCubemapSkybox(JsonCubemapSkyboxProperties props)
    {
        Material mat = new Material(Shader.Find("Skybox/Cubemap"));
        if (mat == null)
        {
            Debug.LogError("Failed to find 'Skybox/Cubemap' shader. Make sure it's included in your project.");
            return null;
        }

        if (string.IsNullOrEmpty(props.cubemap_asset_path))
        {
            Debug.LogError("Cubemap skybox type requires 'cubemap_asset_path'.");
            return null;
        }

        // Load Cubemap from Resources folder
        Cubemap cubemap = Resources.Load<Cubemap>(props.cubemap_asset_path);
        if (cubemap == null)
        {
            Debug.LogError($"Failed to load Cubemap from path: 'Resources/{props.cubemap_asset_path}'. " +
                           "Ensure the Cubemap asset exists and is in a 'Resources' folder.");
            return null;
        }

        mat.SetTexture("_Tex", cubemap);
        mat.SetColor("_Tint", props.tint_color.ToUnityColor());
        mat.SetFloat("_Exposure", props.exposure);
        mat.SetFloat("_Rotation", props.rotation);

        return mat;
    }
}

// --- Example Usage (Attach this script to an Empty GameObject in your scene) ---
/*
public class SkyboxManager : MonoBehaviour
{
    [TextArea(5, 20)] // Makes the string field multi-line in Inspector
    public string testAISkyboxResponse = @"
{
  ""skybox_name"": ""SunnyDaySky"",
  ""type"": ""Procedural"",
  ""procedural_properties"": {
    ""sun_disk"": ""HighQuality"",
    ""atmosphere_thickness"": 1.5,
    ""sky_tint"": { ""r"": 0.5, ""g"": 0.7, ""b"": 1.0, ""a"": 1.0 },
    ""ground_color"": { ""r"": 0.3, ""g"": 0.2, ""b"": 0.1, ""a"": 1.0 },
    ""exposure"": 1.2
  }
}
";
    // Example for a Cubemap skybox (requires a Cubemap asset at Resources/Skyboxes/MyCustomCubemap)
    // public string testAISkyboxResponse = @"
    // {
    //   ""skybox_name"": ""SpaceCubemap"",
    //   ""type"": ""Cubemap"",
    //   ""cubemap_properties"": {
    //     ""cubemap_asset_path"": ""Skyboxes/MyCustomCubemap"",
    //     ""tint_color"": { ""r"": 1.0, ""g"": 1.0, ""b"": 1.0, ""a"": 1.0 },
    //     ""exposure"": 1.0,
    //     ""rotation"": 45.0
    //   }
    // }
    // ";


    void Start()
    {
        // For testing, call it directly with the test JSON
        // Ensure the JSON string is clean (no markdown fences or comments)
        SkyboxCreator.CreateSkyboxFromAIResponse(testAISkyboxResponse);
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
