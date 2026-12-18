using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TempOutdoorReconnect
{
    static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Connect(Component owner, string field, cshFireTraining ui, string method)
    {
        var so = new SerializedObject(owner);
        var calls = so.FindProperty(field + ".m_PersistentCalls.m_Calls");
        Require(calls != null, "Missing event " + field);
        calls.arraySize = 1;
        var call = calls.GetArrayElementAtIndex(0);
        call.FindPropertyRelative("m_Target").objectReferenceValue = ui;
        call.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue = "cshFireTraining, Assembly-CSharp";
        call.FindPropertyRelative("m_MethodName").stringValue = method;
        call.FindPropertyRelative("m_Mode").enumValueIndex = 1;
        call.FindPropertyRelative("m_CallState").enumValueIndex = 2;
        call.FindPropertyRelative("m_Arguments.m_ObjectArgument").objectReferenceValue = null;
        call.FindPropertyRelative("m_Arguments.m_ObjectArgumentAssemblyTypeName").stringValue = "UnityEngine.Object, UnityEngine";
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
        Debug.Log("OUTDOOR LINK " + owner.name + " " + field + " -> " + method);
    }
    static void Bind(Component owner, string field, UnityEngine.Object value)
    {
        Require(value != null, "Missing target " + field);
        var so = new SerializedObject(owner);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
    }
    static void CheckEvent(Component owner, string field, cshFireTraining ui, string method)
    {
        var calls = new SerializedObject(owner).FindProperty(field + ".m_PersistentCalls.m_Calls");
        Require(calls.arraySize == 1, "Event count mismatch " + owner.name + " " + field);
        var call = calls.GetArrayElementAtIndex(0);
        Require(call.FindPropertyRelative("m_Target").objectReferenceValue == ui && call.FindPropertyRelative("m_MethodName").stringValue == method && call.FindPropertyRelative("m_CallState").enumValueIndex == 2, "Invalid binding " + owner.name + " " + field);
    }
    [InitializeOnLoadMethod]
    static void AutoReconnect()
    {
        EditorApplication.delayCall += () =>
        {
            if (SessionState.GetBool("TFF_OutdoorReconnect_Executed", false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != "Assets/B/Scene/Test_B_Outdoor.unity") return;
            SessionState.SetBool("TFF_OutdoorReconnect_Executed", true);
            try { Run(); System.IO.File.WriteAllText("Logs/outdoor-reconnect-result.txt", "VERIFIED"); }
            catch (Exception ex) { System.IO.File.WriteAllText("Logs/outdoor-reconnect-result.txt", ex.ToString()); Debug.LogException(ex); }
        };
    }
    [MenuItem("Tools/TFF/Reconnect Outdoor Training")]
    public static void Run()
    {
        const string path = "Assets/B/Scene/Test_B_Outdoor.unity";
        var scene = SceneManager.GetActiveScene();
        if (scene.path != path) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; scene = EditorSceneManager.OpenScene(path); }
        var ui = All<cshFireTraining>(scene).Single();
        var pin = All<cshSafetyPinTransformer>(scene).Single();
        var spray = All<cshExtinguisherSpray>(scene).Single();
        var fires = All<cshFire>(scene);
        Require(fires.Length == 6, "Unexpected fire count " + fires.Length);
        Connect(pin, "onPinPullBlocked", ui, "OnPinPullBlocked");
        Connect(pin, "onPinRemoved", ui, "OnPinRemoved");
        foreach (var fire in fires)
        {
            Connect(fire, "onFireOut", ui, "OnFireOut");
            Connect(fire, "onFireSpread", ui, "OnFireSpread");
            Debug.Log("OUTDOOR FIRE " + fire.name + " active=" + fire.gameObject.activeInHierarchy + " spreads=" + string.Join(",", fire.spreadFires.Select(f => f ? f.name : "NULL")));
            Require(fire.spreadFires.All(f => f && f.GetComponent<cshFire>()), "Bad spread target: " + fire.name);
        }
        var spraySO = new SerializedObject(spray);
        foreach (var field in new[]{"leftInteractors", "rightInteractors", "sprayEffect", "nozzle", "safetyPin"})
        {
            var obj = spraySO.FindProperty(field).objectReferenceValue;
            Require(obj != null, "Missing spray reference " + field);
            Debug.Log("OUTDOOR SPRAY " + field + "=" + obj.name);
        }
        Bind(spray, "trainingUi", ui);
        var pinSO = new SerializedObject(pin);
        foreach (var field in new[]{"bodyGrabbable", "pinSocket"}) Require(pinSO.FindProperty(field).objectReferenceValue != null, "Missing pin reference " + field);
        var zone = All<WindZone>(scene).Single();
        var direction = zone.transform.forward;
        ui.windDirection = new Vector3(direction.x, 0, direction.z).normalized;
        ui.useWind = true;
        ui.startFireCount = fires.Count(f => f.gameObject.activeInHierarchy);
        PrefabUtility.RecordPrefabInstancePropertyModifications(ui);
        var streaks = All<cshWindStreaks>(scene);
        var streak = streaks.Length == 0 ? ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/A/Prefabs/WindStreaks.prefab"), scene)).GetComponent<cshWindStreaks>() : streaks.Single();
        Bind(streak, "trainingUi", ui);
        Bind(streak, "viewAnchor", All<Transform>(scene).Single(t => t.name == "CenterEyeAnchor"));
        Debug.Log("OUTDOOR SETTINGS active fires=" + ui.startFireCount + " wind=" + ui.windDirection);
        EditorSceneManager.MarkSceneDirty(scene);
        Require(EditorSceneManager.SaveScene(scene), "Save failed");
        scene = EditorSceneManager.OpenScene(path);
        ui = All<cshFireTraining>(scene).Single(); pin = All<cshSafetyPinTransformer>(scene).Single();
        CheckEvent(pin, "onPinPullBlocked", ui, "OnPinPullBlocked"); CheckEvent(pin, "onPinRemoved", ui, "OnPinRemoved");
        foreach (var fire in All<cshFire>(scene)) { CheckEvent(fire, "onFireOut", ui, "OnFireOut"); CheckEvent(fire, "onFireSpread", ui, "OnFireSpread"); }
        Require(ui.startFireCount == All<cshFire>(scene).Count(f => f.gameObject.activeInHierarchy), "Saved count mismatch");
        Debug.Log("OUTDOOR RECONNECT VERIFIED");
    }
}
