using UnityEngine;
using UnityEngine.UI;

public class AiGeneratedObject : MonoBehaviour
{
    string promptUsed = "Placeholder prompt";

    [Range(0f, 1f)]
    public float qualityValue;

    string llmResponse = "Placeholder response";

    void OnSliderValueChanged(float newValue)
    {
        Debug.Log("Slider value changed to: " + newValue);
        // You can use 'newValue' to control other aspects of your game,
        // such as volume, brightness, character speed, etc.
    }


    public void SetPromptUsed(string promptUsed)
    {
        this.promptUsed = promptUsed;
    }

    public string GetPromptUsed()
    {
        return promptUsed;
    }

    public void SetResponse(string response)
    {
        this.llmResponse = response;
    }

    public string GetResponse()
    {
        return llmResponse;
    }

    public float GetQualityValue(){
        return qualityValue;
    }
}
