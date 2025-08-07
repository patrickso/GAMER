using UnityEngine;

public class LightingAiAssistant: AiAssistant
{
    public override void HandleAiResponse(string prompt, string response)
    {
        LightingInstantiator.CreateLightsFromAIResponse(response);
    }
}
