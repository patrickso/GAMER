using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using System.Text;
// NOTE: This script relies on the Newtonsoft.Json-for-Unity package
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

/// <summary>
/// Concrete implementation of AbstractLLMRequester for OpenAI's ChatGPT (Chat Completion API).
/// Supports sending text-only prompts or multimodal prompts with text and an image.
/// </summary>
public class ChatGPTRequester : AbstractLLMRequester
{
    // --- OpenAI API Configuration ---
    [SerializeField] // Make it visible in the Inspector
    private string _openAIApiKey = "YOUR_OPENAI_API_KEY_HERE";
    protected override string ApiKey => _openAIApiKey; // Backing for abstract property

    // OpenAI Chat Completions API endpoint
    protected override string ApiUrl => "https://api.openai.com/v1/chat/completions";

    [Tooltip("The OpenAI model to use, e.g., gpt-4o, gpt-4o-mini, gpt-3.5-turbo")]
    [SerializeField]
    private string _modelName = "gpt-4o"; // Default to a recent multimodal model

    // --- JSON Structures for OpenAI Chat Completions API ---

    [Serializable]
    public class OpenAIChatRequestPayload
    {
        [JsonProperty("model")]
        public string model;

        [JsonProperty("messages")]
        public List<Message> messages;

        [JsonProperty("max_tokens", NullValueHandling = NullValueHandling.Ignore)]
        public int? max_tokens; // Optional max tokens

        [JsonProperty("temperature", NullValueHandling = NullValueHandling.Ignore)]
        public float? temperature; // Optional temperature for creativity
    }

    [Serializable]
    public class Message
    {
        [JsonProperty("role")]
        public string role; // e.g., "user", "system", "assistant"

        [JsonProperty("content")]
        public object content; // Can be string or List<ContentPart>

        // Factory method for text-only messages
        public static Message FromText(string text)
        {
            return new Message
            {
                role = "user",
                content = text // For simple string serialization by Json.NET
            };
        }

        // Factory method for multimodal messages (text + image)
        public static Message FromTextAndImage(string text, string imageBase64Data)
        {
            List<ContentPart> parts = new List<ContentPart>();

            if (!string.IsNullOrEmpty(text))
            {
                parts.Add(new ContentPart { type = "text", text = text });
            }

            if (!string.IsNullOrEmpty(imageBase64Data))
            {
                // OpenAI requires base64 images in the format "data:image/png;base64,..."
                string dataUrl = imageBase64Data.StartsWith("data:") ? imageBase64Data : $"data:image/png;base64,{imageBase64Data}";
                parts.Add(new ContentPart { type = "image_url", image_url = new ImageUrl { url = dataUrl } });
            }

            return new Message
            {
                role = "user",
                content = parts // Json.NET will serialize this as an array
            };
        }
    }

    [Serializable]
    public class ContentPart
    {
        [JsonProperty("type")]
        public string type; // "text" or "image_url"

        [JsonProperty("text", NullValueHandling = NullValueHandling.Ignore)]
        public string text; // Used when type is "text"

        [JsonProperty("image_url", NullValueHandling = NullValueHandling.Ignore)]
        public ImageUrl image_url; // Used when type is "image_url"
    }

    [Serializable]
    public class ImageUrl
    {
        [JsonProperty("url")]
        public string url; // Can be a direct URL or a Base64 Data URL (e.g., "data:image/jpeg;base64,...")

        [JsonProperty("detail", NullValueHandling = NullValueHandling.Ignore)]
        public string detail; // Optional: "low", "high", or "auto"
    }

    // --- JSON Structures for OpenAI API Response ---

    [Serializable]
    public class OpenAIChatResponse
    {
        [JsonProperty("id")]
        public string id;

        [JsonProperty("object")]
        public string _object; // Changed to _object to avoid conflict with System.Object

        [JsonProperty("created")]
        public long created;

        [JsonProperty("model")]
        public string model;

        [JsonProperty("choices")]
        public List<Choice> choices;

        [JsonProperty("usage", NullValueHandling = NullValueHandling.Ignore)]
        public Usage usage;
    }

    [Serializable]
    public class Choice
    {
        [JsonProperty("index")]
        public int index;

        [JsonProperty("message")]
        public MessageResponse message; // Message in the response

        [JsonProperty("finish_reason")]
        public string finish_reason;
    }

    [Serializable]
    public class MessageResponse
    {
        [JsonProperty("role")]
        public string role;

        [JsonProperty("content")]
        public string content; // Simple string content for response
    }

    [Serializable]
    public class Usage
    {
        [JsonProperty("prompt_tokens")]
        public int prompt_tokens;

        [JsonProperty("completion_tokens")]
        public int completion_tokens;

        [JsonProperty("total_tokens")]
        public int total_tokens;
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
        List<Message> messages = new List<Message>();

        // Check if we are sending text-only, image-only, or multimodal content
        if (!string.IsNullOrEmpty(promptText) && imageTexture == null)
        {
            // Text-only message
            messages.Add(Message.FromText(promptText));
        }
        else if (imageTexture != null)
        {
            // Multimodal message (text + image) or image-only
            string imageDataBase64 = ConvertTextureToBase64(imageTexture, "image/png"); // Using PNG for consistency
            if (imageDataBase64 == null)
            {
                throw new Exception("Image conversion failed. Check texture settings (Read/Write Enabled).");
            }
            messages.Add(Message.FromTextAndImage(promptText, imageDataBase64));
        }
        else
        {
            throw new Exception("No text or image provided for the OpenAI request.");
        }

        OpenAIChatRequestPayload payload = new OpenAIChatRequestPayload
        {
            model = _modelName,
            messages = messages,
            max_tokens = 30000, // Example: Set a reasonable max token limit
            temperature = 0.7f // Example: Adjust creativity
        };

        // Serialize using Newtonsoft.Json
        string jsonPayload = JsonConvert.SerializeObject(payload, new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            NullValueHandling = NullValueHandling.Ignore // Crucial for omitting null fields
        });

        Debug.Log($"Sending OpenAI JSON payload: {jsonPayload}");

        // Define the custom headers for the OpenAI API
        var customHeaders = new Dictionary<string, string>
        {
            { "Authorization", $"Bearer {ApiKey}" }
        };

        try
        {
            // Await the generic web request from the base class
            string responseJson = await SendWebRequestAsync(jsonPayload, customHeaders);
            Debug.Log($"Raw OpenAI Response: {responseJson}");

            // Handle the OpenAI-specific response parsing here
            OpenAIChatResponse openAIResponse = JsonConvert.DeserializeObject<OpenAIChatResponse>(responseJson);

            if (openAIResponse?.choices?.Count > 0)
            {
                string generatedText = openAIResponse.choices[0].message?.content ?? "No text content found in response.";
                Debug.Log($"Parsed OpenAI Response: {generatedText}");
                return generatedText;
            }
            else
            {
                // Handle cases where the API returns a valid but empty/unexpected response
                Debug.LogWarning("OpenAI API returned an unexpected or empty response.");
                return "Unexpected response from OpenAI API.";
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to parse OpenAI API response: {e.Message}");
            throw new Exception($"Error parsing response: {e.Message}");
        }
    }
}
