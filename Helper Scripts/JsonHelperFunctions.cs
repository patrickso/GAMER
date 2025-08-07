using System;

public class JsonHelperFunctions
{
    public static string CleanAIResponseJson(string rawJson)
    {
        if (string.IsNullOrEmpty(rawJson))
        {
            return rawJson;
        }

        // Trim leading/trailing whitespace, including newlines
        string cleanedJson = rawJson.Trim();

        // Remove leading markdown fence (```json)
        if (cleanedJson.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
        {
            cleanedJson = cleanedJson.Substring("```json".Length).TrimStart(); // Trim after removing fence
        }
        // Remove closing markdown fence (```)
        if (cleanedJson.EndsWith("```"))
        {
            cleanedJson = cleanedJson.Substring(0, cleanedJson.Length - "```".Length).TrimEnd(); // Trim before removing fence
        }

        // IMPORTANT: This part attempts to handle trailing non-JSON characters
        // by finding the last closing brace and truncating anything after it.
        // This is a heuristic and might not be perfect for all malformed inputs.
        int lastBraceIndex = cleanedJson.LastIndexOf('}');
        if (lastBraceIndex != -1 && lastBraceIndex < cleanedJson.Length - 1)
        {
            // If there's content after the last brace, truncate it.
            // This specifically targets the " <message truncated>" type of error.
            cleanedJson = cleanedJson.Substring(0, lastBraceIndex + 1);
        }

        return cleanedJson.Trim(); // Final trim to catch any remaining whitespace
    }
}
