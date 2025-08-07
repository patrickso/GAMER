using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq; // Added for .FirstOrDefault()


public class MultiSelectPopup : PopupWindowContent
{
    static Dictionary<string, bool> itemToValueDict;

    public MultiSelectPopup(List<string> items)
    {
        if (itemToValueDict == null)
        {
            itemToValueDict = new Dictionary<string, bool>();
        }
        foreach(string item in items)
        {
            if (!itemToValueDict.ContainsKey(item))
            {
                itemToValueDict.Add(item, true);
            }
        }
    }

    public override Vector2 GetWindowSize()
    {
        return new Vector2(200, 150);
    }

    public override void OnGUI(Rect rect)
    {
        GUILayout.Label("Prefab Types", EditorStyles.boldLabel);

        List<string> items = itemToValueDict.Keys.ToList();

        foreach (string item in items)
        {
            if (!itemToValueDict.ContainsKey(item)) continue;
            bool toggleValue = EditorGUILayout.Toggle(item, itemToValueDict[item]);

            if (toggleValue != itemToValueDict[item])
            {
                itemToValueDict.Remove(item);
                itemToValueDict.Add(item, toggleValue);
            }
        }
    }

    public override void OnOpen()
    {
        Debug.Log("Popup opened: " + this);
    }

    public override void OnClose()
    {
        Debug.Log("Popup closed: " + this);
    }
}