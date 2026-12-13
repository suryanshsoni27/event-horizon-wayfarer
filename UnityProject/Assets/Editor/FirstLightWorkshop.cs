using UnityEditor;
using UnityEngine;

public sealed class FirstLightWorkshop : EditorWindow
{
    float weather = -1;

    [MenuItem("Wayfarer/First Light/Inspect route settings")]
    static void SelectRoute()
    {
        var route = Resources.Load<FirstLightSettings>("FirstLightRoute");
        Selection.activeObject = route;
        EditorGUIUtility.PingObject(route);
    }

    [MenuItem("Wayfarer/First Light/Play Mode location tools")]
    static void Open() => GetWindow<FirstLightWorkshop>("First Light");

    void OnGUI()
    {
        var game = EditorApplication.isPlaying ? Object.FindFirstObjectByType<DefenseGame>() : null;
        if (!game)
        {
            EditorGUILayout.HelpBox(
                "Enter Play Mode in Orbit to inspect the route.",
                MessageType.Info
            );
            return;
        }
        EditorGUILayout.LabelField(game.FirstLightDevelopmentStats());
        EditorGUILayout.LabelField("Preview checkpoint", EditorStyles.boldLabel);
        if (GUILayout.Button("Saltglass apartment"))
            game.PreviewFirstLight(0);
        if (GUILayout.Button("Daybreak Quay café"))
            game.PreviewFirstLight(1);
        if (GUILayout.Button("Cutter airlock"))
            game.PreviewFirstLight(2);
        if (GUILayout.Button("Dawnport launch"))
            game.PreviewFirstLight(3);
        EditorGUI.BeginChangeCheck();
        weather = EditorGUILayout.Slider("Harbor storm", weather, -1, 1);
        if (EditorGUI.EndChangeCheck())
            game.PreviewFirstLightWeather(weather);
        EditorGUILayout.HelpBox(
            "Preview checkpoints use the Unity temporary cache. Set storm below zero for the authored forecast.",
            MessageType.None
        );
    }
}
