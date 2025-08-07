using UnityEngine;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;

public enum AiServices
{
    CHATGPT,
    GEMINI,
    MANUAL
}

public class AiAssistant : MonoBehaviour
{
    public AiServices service = AiServices.GEMINI;

    public string assistantHeaderPrompt = "";

    string lastPromptPath = "Assets/PromptData/lastPrompt.txt";
    protected string lastResponsePath = "Assets/PromptData/lastResponse.txt";

    protected string manualResponsePath = "Assets/PromptData/manualResponse.txt";

    public ChatGPTRequester chatGptRequester;
    public GeminiDirectRequester geminiRequester;

    string lastPrompt;
    string aiPrompt;

    string fullContext;

    public virtual void BuildPrompt()
    {
        return;
    }

    public virtual void CreateFromPrompt(string userInput)
    {
        EstablishContext();
        if (userInput != "")
        {
            PromptAi(userInput);
        }
    }

    public virtual void CreateFromPromptWithImage(string userInput, Texture2D image)
    {
        EstablishContext();
        PromptAiWithImage(userInput, image);
    }

    public virtual void EstablishContext()
    {
        string context = IOFunctions.ReadFile(assistantHeaderPrompt);
        Debug.Log("Context: "+context);
        SetContext(context);
    }

    public void SetContext(string context)
    {
        fullContext = context;
    }

    public string GetFullContext()
    {
        return fullContext;
    }

    public virtual async void PromptAi(string prompt)
    {
        IOFunctions.ClearFile(prompt, lastPromptPath);

        string response = "";
        switch (service)
        {
            case AiServices.CHATGPT:
                response = await chatGptRequester.GenerateContent(GetFullContext() + prompt, null);
                break;
            case AiServices.GEMINI:
                response = await geminiRequester.GenerateContent(GetFullContext() + prompt, null);
                 break;
            case AiServices.MANUAL:
                response = IOFunctions.ReadFile(manualResponsePath);
                break;
        }
        HandleAiResponse(prompt, response);
        IOFunctions.ClearFile(response, lastResponsePath);
    }

    public virtual async void PromptAiWithImage(string prompt, Texture2D image)
    {
        IOFunctions.ClearFile(prompt, lastPromptPath);

        string response = "";
        switch (service)
        {
            case AiServices.CHATGPT:
                response = await chatGptRequester.GenerateContent(GetFullContext() + prompt, image);
                break;
            case AiServices.GEMINI:
                response = await geminiRequester.GenerateContent(GetFullContext() + prompt, image);
                 break;
            case AiServices.MANUAL:
                response = IOFunctions.ReadFile(manualResponsePath);
                break;
        }
        HandleAiResponse(prompt, response);
        IOFunctions.ClearFile(response, lastResponsePath);
    }

    public virtual void HandleAiResponse(string prompt, string response)
    {
        Debug.Log("Prompt: " + prompt);
        Debug.Log("AI Response: " + response);
    }

    public string GetLastPrompt()
    {
        return IOFunctions.ReadFile(lastPromptPath);
    }
}