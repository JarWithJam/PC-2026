using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using SimulationCourse;

public static class KartPracticeVerification
{
    public static void Run()
    {
        EditorSceneManager.OpenScene(KartPracticeBuilder.ScenePath);
        var kart = UnityEngine.Object.FindFirstObjectByType<KartController>();
        var body = kart.GetComponent<Rigidbody>(); var box = kart.GetComponent<BoxCollider>();
        Require(body.mass == 220 && body.linearDamping == 0 && body.angularDamping == 0.5f && body.constraints == RigidbodyConstraints.None, "Physical chassis: mass, damping, no locked axes");
        Require(box.sharedMaterial.dynamicFriction == 0 && box.sharedMaterial.staticFriction == 0
            && box.sharedMaterial.frictionCombine == PhysicsMaterialCombine.Minimum, "Chassis contact has no friction");
        Require(kart.GetComponentsInChildren<Collider>().Length == 1, "Visuals have no colliders and no WheelCollider");
        string[] fields = { "_frontLeftWheel", "_frontRightWheel", "_rearLeftWheel", "_rearRightWheel" };
        for (int i = 0; i < 4; i++)
        {
            var wheel = Get<Transform>(kart, fields[i]);
            Require(Vector3.Distance(wheel.localPosition, new Vector3(i % 2 == 0 ? -0.55f : 0.55f, 0, i < 2 ? 0.7f : -0.7f)) < 0.001f, "Wheel point " + i + " matches practice 9");
        }
        Require(Get<Vector3>(kart, "_centerOfMass").y == 0.15f && Get<float>(kart, "_frontAxleShare") == 0.45f, "Low centre of mass and static weight share");
        var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/4/Input/KartControls.inputactions");
        var move = input.FindAction("Kart/Move"); var handbrake = input.FindAction("Kart/Handbrake");
        Require(move.type == InputActionType.Value && move.expectedControlType == "Vector2" && move.bindings.Any(b => b.path == "<Gamepad>/leftStick"), "Move has keyboard and gamepad bindings");
        Require(handbrake.type == InputActionType.Button && handbrake.bindings.Any(b => b.path == "<Keyboard>/space")
            && handbrake.bindings.Any(b => b.path == "<Gamepad>/buttonSouth"), "Handbrake is a separate button action");
        Require(Get<InputActionReference>(kart, "_moveActionRef").action.id == move.id
            && Get<InputActionReference>(kart, "_handbrakeActionRef").action.id == handbrake.id, "Scene input references are assigned");
        foreach (string name in new[] { "KartController", "KartEngine", "KartTelemetry" })
            Require(File.ReadAllBytes("Assets/4/Scripts/" + name + ".cs").SequenceEqual(File.ReadAllBytes("ReferenceScripts/Kart/" + name + ".cs.txt")), name + " is the complete course source");
        Require(UnityEngine.Object.FindFirstObjectByType<KartTelemetry>() != null && UnityEngine.Object.FindFirstObjectByType<GateCourse>().Total == 8, "Telemetry and optional eight-checkpoint course exist");
        foreach (var scene in EditorBuildSettings.scenes.Where(s => s.enabled))
        {
            var loaded = EditorSceneManager.OpenScene(scene.path);
            foreach (var root in loaded.GetRootGameObjects())
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) == 0, "No missing scripts: " + scene.path + "/" + transform.name, false);
        }
        Directory.CreateDirectory("Verification/Kart");
        File.WriteAllText("Verification/Kart/editor-checks.txt", "PASS: Course classes preserved; all four scenes have no missing scripts.\n");
        Debug.Log("KART EDITOR VERIFICATION PASSED");
    }

    public static void Preview()
    {
        EditorSceneManager.OpenScene(KartPracticeBuilder.ScenePath);
        Directory.CreateDirectory("Verification/Kart");
        var camera = Camera.main;
        Capture(camera, "behind-kart");
        camera.transform.position = new Vector3(39.2f, 2.4f, 3.8f); camera.transform.LookAt(new Vector3(35, 0.3f, 0));
        Capture(camera, "kart-model");
        camera.transform.position = new Vector3(0, 100, -65); camera.transform.LookAt(Vector3.zero);
        Capture(camera, "track");
    }

    private static void Capture(Camera camera, string name)
    {
        var rt = new RenderTexture(1600, 1000, 24); var image = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
        camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0); image.Apply();
        File.WriteAllBytes("Verification/Kart/" + name + ".png", image.EncodeToPNG());
        camera.targetTexture = null; RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(rt);
    }

    internal static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    private static void Require(bool condition, string message, bool log = true)
    { if (!condition) throw new Exception("FAIL: " + message); if (log) Debug.Log("PASS: " + message); }
}
