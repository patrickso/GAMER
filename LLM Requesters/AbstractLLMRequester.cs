using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using System;

/// <summary>
/// An abstract base class for requesting data from an LLM API.
/// This version provides a generic asynchronous web request method,
/// but leaves the specific payload creation, headers, and response parsing
/// to derived classes.
/// </summary>
public abstract class AbstractLLMRequester : MonoBehaviour
{
    // These properties must be implemented by the derived class
    protected abstract string ApiKey { get; }
    protected abstract string ApiUrl { get; }

    /// <summary>
    /// The public-facing asynchronous method that derived classes must implement.
    /// It handles the entire request-response cycle and returns the parsed result.
    /// </summary>
    /// <param name="promptText">The text prompt for the LLM.</param>
    /// <param name="imageTexture">An optional image to send with the prompt.</param>
    /// <returns>A Task that returns the generated string.</returns>
    public abstract Task<string> GenerateContent(string promptText, Texture2D imageTexture);

    /// <summary>
    /// A protected helper method to perform a generic asynchronous UnityWebRequest.
    /// This keeps the core network logic in a single place.
    /// </summary>
    /// <param name="payloadJson">The JSON string to send in the request body.</param>
    /// <param name="customHeaders">A dictionary of headers specific to the API.</param>
    /// <returns>A Task that returns the raw JSON response string from the server.</returns>
    protected async Task<string> SendWebRequestAsync(string payloadJson, Dictionary<string, string> customHeaders)
    {
        if (string.IsNullOrEmpty(ApiKey) || ApiKey == "YOUR_API_KEY_HERE" || ApiKey == "YOUR_GEMINI_API_KEY_HERE" || ApiKey == "YOUR_OPENAI_API_KEY_HERE")
        {
            Debug.LogError("API Key is not set or is the default placeholder. Please assign your actual API key.");
            throw new System.Exception("API Key not configured.");
        }

        using (UnityWebRequest request = new UnityWebRequest(ApiUrl, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(payloadJson);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            // Add custom headers from the derived class
            foreach (var header in customHeaders)
            {
                request.SetRequestHeader(header.Key, header.Value);
            }

            // Wait for the request to complete asynchronously without blocking the main thread
            var operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                await Task.Delay(100);
            }

            // Check for network or protocol errors
            if (request.result == UnityWebRequest.Result.ConnectionError ||
                request.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError($"LLM API Error: {request.error}\nResponse: {request.downloadHandler.text}");
                throw new System.Exception($"LLM API Request Failed: {request.error}");
            }

            // Return the raw response text
            return request.downloadHandler.text;
        }
    }

    /// <summary>
    /// Helper method to convert a Texture2D to a Base64 string for image-in-prompt requests.
    /// </summary>
    protected string ConvertTextureToBase64(Texture2D texture, string mimeType)
    {
        if (texture == null || !texture.isReadable)
        {
            Debug.LogError("Texture is null or not readable. Ensure 'Read/Write Enabled' is checked in the texture's import settings.");
            return null;
        }

        byte[] bytes;
        if (mimeType == "image/png")
        {
            bytes = texture.EncodeToPNG();
        }
        else if (mimeType == "image/jpeg")
        {
            bytes = texture.EncodeToJPG();
        }
        else
        {
            Debug.LogError($"Unsupported MIME type: {mimeType}");
            return null;
        }

        return Convert.ToBase64String(bytes);
    }
}
