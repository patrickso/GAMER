using UnityEngine;

public class SkyboxAiAssistant: AiAssistant
{
  public override void HandleAiResponse(string prompt, string response)
    {
        SkyboxCreator.CreateSkyboxFromAIResponse(response);
    }  
}