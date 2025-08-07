using UnityEngine;
using System;
using System.Collections.Generic;

// --- JSON Data Structures (Serializable for JsonUtility) ---

// Overall Prefab Data
[Serializable]
public class JsonPrefabData
{
    public string prefab_id;
    public string category = "undefined"; // Default category
    public JsonDimensions dimensions;
    public Vector3 pivot_offset = Vector3.zero; // Assuming pivot is at GameObject's origin by default
    public List<string> tags = new List<string>();
    public List<JsonConnectionPoint> connection_points = new List<JsonConnectionPoint>();
    public JsonInternalStructure internal_structure = new JsonInternalStructure();
}

[Serializable]
public class JsonDimensions
{
    public float width;
    public float height;
    public float depth;
}

[Serializable]
public class JsonConnectionPoint
{
    public string id;
    public string type;
    public string direction; // e.g., "north", "south", "up", "down"
    public Vector3 offset;    // Local position relative to prefab pivot
    public List<string> compatible_types = new List<string>();
}

[Serializable]
public class JsonInternalStructure
{
    public List<JsonCollisionShape> collision_shapes = new List<JsonCollisionShape>();
    public List<JsonWalkableArea> walkable_areas = new List<JsonWalkableArea>(); // Placeholder
    public List<JsonInteractionPoint> interaction_points = new List<JsonInteractionPoint>(); // Placeholder
    public List<JsonSubComponent> sub_components = new List<JsonSubComponent>(); // Placeholder
}

[Serializable]
public class JsonCollisionShape
{
    public string type; // "box", "sphere", "capsule", "mesh_collider"
    public Vector3 center; // Local center relative to prefab pivot
    public Vector3? size;   // For box/capsule (width, height, depth or radius, height)
    public float? radius;  // For sphere/capsule
    public float? height;  // For capsule
    public bool is_trigger;
    public string material_tag = "solid"; // e.g., "solid", "breakable", "water"
}

[Serializable]
public class JsonWalkableArea
{
    public string type; // e.g., "box", "nav_mesh_ref"
    public Vector3 center;
    public Vector3 size;
}

[Serializable]
public class JsonInteractionPoint
{
    public string id;
    public string type; // e.g., "button", "lever", "seat"
    public Vector3 offset;
}

[Serializable]
public class JsonSubComponent
{
    public string name;
    public string type; // e.g., "light_source", "window", "vent"
    public Vector3 position;
    public Vector3? size;
    public List<string> tags = new List<string>();
}


// --- Mesh Exporter Functionality ---

public static class PrefabExporter
{
    /// <summary>
    /// Converts a Unity GameObject (representing a prefab) into its JSON representation
    /// based on the "minimal data" design for LLM consumption.
    /// This function extracts geometric and collider data automatically.
    /// Semantic data (tags, connection points, interaction points, sub-components)
    /// must be manually managed (e.g., via custom scripts/editor data).
    /// </summary>
    /// <param name="prefabRoot">The root GameObject of the prefab.</param>
    /// <returns>A JSON string representing the prefab's data, or null if an error occurs.</returns>
    public static string GetPrefabJsonRepresentation(GameObject prefabRoot)
    {
        if (prefabRoot == null)
        {
            Debug.LogError("Error: Prefab root GameObject cannot be null.");
            return null;
        }

        JsonPrefabData prefabData = new JsonPrefabData();
        prefabData.prefab_id = prefabRoot.name;

        // --- 1. Get Bounding Box Dimensions ---
        // Calculate a combined bounds for all renderers in the prefab.
        // This is a more robust way to get overall dimensions.
        Renderer[] renderers = prefabRoot.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds combinedBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                combinedBounds.Encapsulate(renderers[i].bounds);
            }

            // Convert world bounds to local bounds relative to the prefabRoot
            Vector3 localCenter = prefabRoot.transform.InverseTransformPoint(combinedBounds.center);
            Vector3 localSize = combinedBounds.size; // Size is the same regardless of transform

            prefabData.dimensions = new JsonDimensions
            {
                width = localSize.x,
                height = localSize.y,
                depth = localSize.z
            };
            // Pivot offset can be set to the center of the calculated bounds
            prefabData.pivot_offset = localCenter;
        }
        else
        {
            Debug.LogWarning($"Warning: No renderers found on prefab '{prefabRoot.name}'. Dimensions will be zero.");
            prefabData.dimensions = new JsonDimensions { width = 0, height = 0, depth = 0 };
        }


        // --- 2. Get Primitive Collision Shapes ---
        Collider[] colliders = prefabRoot.GetComponentsInChildren<Collider>(true);
        foreach (Collider col in colliders)
        {
            JsonCollisionShape jsonCol = new JsonCollisionShape();
            jsonCol.is_trigger = col.isTrigger;
            jsonCol.material_tag = col.sharedMaterial != null ? col.sharedMaterial.name : "solid";

            Vector3 worldColliderCenter; // To store world position of collider's center

            if (col is BoxCollider boxCol)
            {
                jsonCol.type = "box";
                // Get world center of the box collider
                worldColliderCenter = boxCol.transform.TransformPoint(boxCol.center);
                jsonCol.size = Vector3.Scale(boxCol.size, boxCol.transform.localScale); // Account for collider's own scale
            }
            else if (col is SphereCollider sphereCol)
            {
                jsonCol.type = "sphere";
                // Get world center of the sphere collider
                worldColliderCenter = sphereCol.transform.TransformPoint(sphereCol.center);
                jsonCol.radius = sphereCol.radius * sphereCol.transform.localScale.x; // Assuming uniform scale for sphere
            }
            else if (col is CapsuleCollider capsuleCol)
            {
                jsonCol.type = "capsule";
                // Get world center of the capsule collider
                worldColliderCenter = capsuleCol.transform.TransformPoint(capsuleCol.center);
                jsonCol.radius = capsuleCol.radius * capsuleCol.transform.localScale.x; // Assuming uniform scale for radius
                jsonCol.height = capsuleCol.height * capsuleCol.transform.localScale.y; // Account for height scale
            }
            else if (col is MeshCollider meshCol)
            {
                jsonCol.type = "mesh_collider";
                // For MeshCollider, its center can be derived from its bounds.
                // Bounds.center is already in world space if renderer/collider is enabled.
                worldColliderCenter = meshCol.bounds.center;
                if (meshCol.sharedMesh != null)
                {
                    jsonCol.size = meshCol.sharedMesh.bounds.size; // Bounding box of the shared mesh
                }
                // If you have a way to know if a mesh collider should be treated as convex by the LLM:
                // jsonCol.is_convex = meshCol.convex;
            }
            else
            {
                Debug.LogWarning($"Unsupported collider type '{col.GetType().Name}' on '{col.gameObject.name}'. Skipping.");
                continue;
            }

            // Convert the collider's world center to local space relative to the prefabRoot
            jsonCol.center = prefabRoot.transform.InverseTransformPoint(worldColliderCenter);

            prefabData.internal_structure.collision_shapes.Add(jsonCol);
        }

        // --- 3. Semantic Data (Placeholders - YOU MUST POPULATE THESE!) ---
        // This is the part Unity cannot infer. You need a system to define these
        // E.g., custom MonoBehaviours attached to your prefab that hold this data,
        // or a custom editor window where you define these properties for your prefab.

        // Example: If you had a custom script called 'PrefabMetadata' on your prefabRoot:
        // PrefabMetadata metadata = prefabRoot.GetComponent<PrefabMetadata>();
        // if (metadata != null)
        // {
        //     prefabData.category = metadata.category;
        //     prefabData.tags = new List<string>(metadata.tags);
        //     prefabData.connection_points = metadata.connectionPoints; // Assuming direct compatibility
        //     prefabData.internal_structure.interaction_points = metadata.interactionPoints;
        //     prefabData.internal_structure.walkable_areas = metadata.walkableAreas;
        //     prefabData.internal_structure.sub_components = metadata.subComponents;
        // }
        // For this generic function, we'll leave them as empty lists,
        // or populate with dummy data for illustration:

        // Dummy Data for demonstration:
        // prefabData.category = "structural";
        // prefabData.tags.Add("wall");
        // prefabData.tags.Add("modular");
        // prefabData.connection_points.Add(new JsonConnectionPoint
        // {
        //     id = "north_end", type = "wall_end", direction = "north", offset = new Vector3(0, 1.5f, 2f), compatible_types = new List<string> { "wall_end", "doorway" }
        // });
        // prefabData.internal_structure.walkable_areas.Add(new JsonWalkableArea
        // {
        //     type = "box", center = new Vector3(0, 0.1f, 0), size = new Vector3(4, 0.2f, 4)
        // });


        try
        {
            // Serialize to JSON with pretty printing
            string jsonString = JsonUtility.ToJson(prefabData, true);
            return jsonString;
        }
        catch (Exception ex)
        {
            Debug.LogError($"An error occurred during JSON serialization for prefab '{prefabRoot.name}': {ex.Message}");
            return null;
        }
    }

    // --- Example Usage (Attach this script to a GameObject in your scene) ---
    /*
    public class PrefabJsonTest : MonoBehaviour
    {
        public GameObject targetPrefab; // Drag your prefab asset here in the inspector

        void Start()
        {
            if (targetPrefab != null)
            {
                // Instantiate the prefab in the scene to get a GameObject instance
                // if you are dragging a Project asset. If targetPrefab is already
                // an instance in the scene, you can pass it directly.
                GameObject instance = Instantiate(targetPrefab);
                string jsonOutput = PrefabExporter.GetPrefabJsonRepresentation(instance);
                Destroy(instance); // Clean up the instantiated object

                if (jsonOutput != null)
                {
                    Debug.Log($"JSON for '{targetPrefab.name}':\n" + jsonOutput);
                }
            }
            else
            {
                Debug.LogWarning("Please assign a GameObject/Prefab to the 'targetPrefab' field in the Inspector.");
            }
        }
    }
    */
}