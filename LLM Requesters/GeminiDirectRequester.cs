using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using System;
using System.Text;
// NOTE: This script relies on the Newtonsoft.Json-for-Unity package
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

/// <summary>
/// Concrete implementation of AbstractLLMRequester for Google's Gemini API.
/// This class handles the specific JSON payload and response format for Gemini.
/// </summary>
public class GeminiDirectRequester : AbstractLLMRequester
{
    // --- Gemini API Configuration ---
    [SerializeField] // Make it visible in the Inspector
    private string _geminiApiKey = "YOUR_GEMINI_API_KEY_HERE";
    protected override string ApiKey => _geminiApiKey;

    [Tooltip("The Gemini model to use, e.g., gemini-1.5-pro, gemini-1.5-flash")]
    [SerializeField]
    private string _modelName = "gemini-1.5-flash"; // Default to a recent model

    protected override string ApiUrl => $"https://generativelanguage.googleapis.com/v1beta/models/{_modelName}:generateContent";

    // --- JSON Structures for Gemini API Request ---

    [Serializable]
    public class Part
    {
        [JsonProperty("text", NullValueHandling = NullValueHandling.Ignore)]
        public string text;

        [JsonProperty("inlineData", NullValueHandling = NullValueHandling.Ignore)]
        public InlineData inlineData;
    }

    [Serializable]
    public class InlineData
    {
        [JsonProperty("mimeType")]
        public string mimeType;

        [JsonProperty("data")]
        public string data; // Base64 encoded image data
    }

    [Serializable]
    public class Content
    {
        [JsonProperty("parts")]
        public List<Part> parts;
    }

    [Serializable]
    public class GeminiRequestPayload
    {
        [JsonProperty("contents")]
        public List<Content> contents;
    }

    // --- JSON Structures for Gemini API Response ---

    [Serializable]
    public class Candidate
    {
        [JsonProperty("content")]
        public Content content;
    }

    [Serializable]
    public class GeminiResponsePayload
    {
        [JsonProperty("candidates")]
        public List<Candidate> candidates;
    }

    // -----------------------------------------------------------

    /// <summary>
    /// Implements the abstract GenerateContent method using async/await.
    /// This is the public method you will call.
    /// </summary>
    /// <param name="promptText">The text prompt for the LLM.</param>
    /// <param name="imageTexture">Optional: The Texture2D to send as an image. If null, only text is sent.</param>
    /// <returns>A Task that returns the generated string.</returns>
    public override async Task<string> GenerateContent(string promptText, Texture2D imageTexture)
    {
        var parts = new List<Part>();

        if (!string.IsNullOrEmpty(promptText))
        {
            parts.Add(new Part { text = promptText });
        }

        if (imageTexture != null)
        {
            string base64Image = ConvertTextureToBase64(imageTexture, "image/png");
            if (string.IsNullOrEmpty(base64Image))
            {
                throw new Exception("Failed to convert image to Base64.");
            }
            parts.Add(new Part
            {
                inlineData = new InlineData
                {
                    mimeType = "image/png",
                    data = base64Image
                }
            });
        }

        if (parts.Count == 0)
        {
            throw new Exception("No text or image provided for the Gemini request.");
        }

        var payload = new GeminiRequestPayload
        {
            contents = new List<Content>
            {
                new Content { parts = parts }
            }
        };

        // Serialize the payload to a JSON string using Newtonsoft.Json
        string jsonPayload = JsonConvert.SerializeObject(payload, new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            NullValueHandling = NullValueHandling.Ignore
        });

        Debug.Log($"Sending Gemini JSON payload: {jsonPayload}");

        // Define the custom headers for the Gemini API
        var customHeaders = new Dictionary<string, string>
        {
            { "x-goog-api-key", ApiKey }
        };

        try
        {
            // Await the generic web request from the base class
            // This is the line that was missing the customHeaders argument.
            string responseJson = await SendWebRequestAsync(jsonPayload, customHeaders);
            Debug.Log($"Raw Gemini Response: {responseJson}");

            // Handle the Gemini-specific response parsing here
            var geminiResponse = JsonConvert.DeserializeObject<GeminiResponsePayload>(responseJson);

            if (geminiResponse?.candidates?.Count > 0)
            {
                var firstPart = geminiResponse.candidates[0]?.content?.parts[0];
                if (firstPart != null && !string.IsNullOrEmpty(firstPart.text))
                {
                    string generatedText = firstPart.text;
                    Debug.Log($"Parsed Gemini Response: {generatedText}");
                    return generatedText;
                }
            }

            // If we get here, the response was unexpected
            Debug.LogWarning("Gemini API returned an unexpected or empty response.");
            return "Unexpected response from Gemini API.";
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to parse Gemini API response: {e.Message}");
            throw new Exception($"Error parsing response: {e.Message}");
        }
    }
}
