using System.IO;
using UnityEngine;
using System;
using System.Collections.Generic;

// Static class for logging AI data to a CSV file.
public static class AiLogger
{
    private const string CsvHeader = "Timestamp,QualityValue,Prompt,Response\n";

    /// <summary>
    /// Recursively finds all active AiGeneratedObject components in the scene,
    /// logs their data to a CSV file, and appends a new row for each component.
    /// </summary>
    /// <param name="filePath">The absolute path where the CSV file should be saved.</param>
    public static void LogAiDataToCsv(string filePath)
    {
        // Check if the file exists to determine if a header is needed.
        bool fileExists = File.Exists(filePath);

        AiGeneratedObject[] aiObjects = new AiGeneratedObject[0];
        try
        {
            // Use StreamWriter with 'true' to append to the file.
            using (StreamWriter writer = new StreamWriter(filePath, true))
            {
                // Write the header only if the file did not exist.
                if (!fileExists)
                {
                    writer.Write(CsvHeader);
                    Debug.Log($"Created new CSV file with header at: {filePath}");
                }

                // Get all active AiGeneratedObject components in the scene.
                // This is a more direct and performant way to find all relevant objects
                // than recursively searching the entire scene hierarchy.
                aiObjects = GameObject.FindObjectsOfType<AiGeneratedObject>();

                if (aiObjects.Length == 0)
                {
                    Debug.LogWarning("No active AiGeneratedObject components found in the scene to log.");
                    return;
                }

                foreach (AiGeneratedObject obj in aiObjects)
                {
                    string timestamp = DateTime.Now.ToString("o"); // ISO 8601 format
                    float quality = obj.GetQualityValue();
                    string prompt = EscapeCsvString(obj.GetPromptUsed());
                    string response = EscapeCsvString(obj.GetResponse());

                    // Construct the CSV row.
                    string csvRow = $"{timestamp},{quality},{prompt},{response}\n";
                    writer.Write(csvRow);
                }
            }

            Debug.Log($"Successfully logged data for {aiObjects.Length} AI-generated objects to CSV.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to write to CSV file: {ex.Message}");
        }
    }

    /// <summary>
    /// Escapes a string for use in CSV by enclosing it in double quotes if it contains
    /// commas, double quotes, or newlines. Any existing double quotes are escaped.
    /// </summary>
    /// <param name="input">The string to escape.</param>
    /// <returns>The escaped string for CSV.</returns>
    private static string EscapeCsvString(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return "\"\"";
        }

        bool mustQuote = input.Contains(",") || input.Contains("\"") || input.Contains("\n") || input.Contains("\r");
        if (mustQuote)
        {
            // Escape existing double quotes by doubling them.
            input = input.Replace("\"", "\"\"");
            return $"\"{input}\"";
        }

        return input;
    }
}