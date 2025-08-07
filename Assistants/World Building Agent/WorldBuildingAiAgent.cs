using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Linq; // Added for .FirstOrDefault()

public class WorldBuildingAiAgent : AiAssistant
{

    public string imageReferencePath = "Assets/AiReferenceImages/ReferenceImage.jpg";

    public PrefabPlacementAiAssistant prefabPlacementAiAssistant;
    public LightingAiAssistant lightingAiAssistant;
    public SkyboxAiAssistant skyboxAiAssistant;


    public override void HandleAiResponse(string prompt, string response)
    {
        SceneOrchestrationPrompts prompts = OrchestratorResponseParser.ParseOrchestratorResponse(response);

            prefabPlacementAiAssistant.CreateFromPrompt(prompts.prefab_placement_prompt);
            lightingAiAssistant.CreateFromPrompt(prompts.lighting_prompt);
            skyboxAiAssistant.CreateFromPrompt(prompts.skybox_prompt);
    }

    public override void EstablishContext()
    {
        string headerDescription = IOFunctions.ReadFile(assistantHeaderPrompt);

        prefabPlacementAiAssistant.ProcessPrefabs();
        lightingAiAssistant.EstablishContext();
        skyboxAiAssistant.EstablishContext();

        string context = headerDescription + prefabPlacementAiAssistant.GetFullContext() + lightingAiAssistant.GetFullContext() + skyboxAiAssistant.GetFullContext();

        base.SetContext(context);
    }

}
