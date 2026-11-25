using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TerritoryTerrainPlacementPrototype))]
public class TerritoryTerrainPlacementPrototypeEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var prototype = (TerritoryTerrainPlacementPrototype)target;
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Detail Map Actions", EditorStyles.boldLabel);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Generate Detail Map"))
            {
                Undo.RecordObject(prototype, "Generate Detail Map Placement");
                prototype.GenerateDetailMap();
                EditorUtility.SetDirty(prototype);
            }

            if (GUILayout.Button("Clear Features"))
            {
                Undo.RecordObject(prototype, "Clear Detail Map Features");
                prototype.ClearDetailMapFeatures();
                EditorUtility.SetDirty(prototype);
            }
        }

        if (GUILayout.Button("Clear All"))
        {
            Undo.RecordObject(prototype, "Clear All Detail Map Placement");
            prototype.ClearAll();
            EditorUtility.SetDirty(prototype);
        }
    }
}
