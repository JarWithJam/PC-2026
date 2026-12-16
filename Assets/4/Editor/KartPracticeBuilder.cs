using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using SimulationCourse;

public static class KartPracticeBuilder
{
    public const string Root = "Assets/4";
    public const string ScenePath = "Assets/Scenes/Assignment04_Kart.unity";
    public const string PrefabPath = Root + "/Prefabs/Kart.prefab";

    [MenuItem("Practices/Build kart assignment 4")]
    public static void Build()
    {
        foreach (string dir in new[] { "/Materials", "/Prefabs", "/Input" }) Directory.CreateDirectory(Root + dir);
        AssetDatabase.Refresh();
        var asphalt = Material("Asphalt", new Color(0.13f, 0.16f, 0.20f));
        var red = Material("KartRed", new Color(0.85f, 0.09f, 0.055f));
        var dark = Material("Rubber", new Color(0.035f, 0.043f, 0.055f));
        var metal = Material("Metal", new Color(0.52f, 0.60f, 0.67f));
        var white = Material("TrackWhite", new Color(0.91f, 0.94f, 0.96f));
        var green = Material("Grass", new Color(0.15f, 0.29f, 0.23f));
        var yellow = Material("Marker", new Color(1f, 0.73f, 0.1f));
        var friction = new PhysicsMaterial("Frictionless")
        {
            dynamicFriction = 0, staticFriction = 0,
            frictionCombine = PhysicsMaterialCombine.Minimum, bounciness = 0,
            bounceCombine = PhysicsMaterialCombine.Minimum
        };
        AssetDatabase.CreateAsset(friction, Root + "/Materials/Frictionless.physicMaterial");
        var input = ScriptableObject.CreateInstance<InputActionAsset>();
        var map = input.AddActionMap("Kart");
        var move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
        move.AddCompositeBinding("2DVector(mode=2)").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        move.AddBinding("<Gamepad>/leftStick");
        var brake = map.AddAction("Handbrake", InputActionType.Button);
        brake.AddBinding("<Keyboard>/space"); brake.AddBinding("<Gamepad>/buttonSouth");
        File.WriteAllText(Root + "/Input/KartControls.inputactions", input.ToJson());
        UnityEngine.Object.DestroyImmediate(input);
        AssetDatabase.Refresh();
        input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "/Input/KartControls.inputactions");
        var moveRef = InputActionReference.Create(input.FindAction("Kart/Move"));
        var brakeRef = InputActionReference.Create(input.FindAction("Kart/Handbrake"));
        AssetDatabase.CreateAsset(moveRef, Root + "/Input/Move.asset");
        AssetDatabase.CreateAsset(brakeRef, Root + "/Input/Handbrake.asset");

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientLight = new Color(0.62f, 0.68f, 0.76f);
        RenderSettings.fog = true; RenderSettings.fogColor = new Color(0.58f, 0.71f, 0.82f); RenderSettings.fogDensity = 0.0015f;
        var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional;
        sun.intensity = 1.25f; sun.transform.rotation = Quaternion.Euler(48, -32, 0); sun.shadows = LightShadows.Soft;
        Shape("Ground", PrimitiveType.Cube, null, new Vector3(0, -0.5f, 0), new Vector3(2000, 1, 2000), green, true);
        // The large flat pad also allows a continuous acceleration demonstration.
        Shape("DrivingPad", PrimitiveType.Cube, null, new Vector3(0, -0.025f, 0), new Vector3(150, 0.05f, 150), asphalt);
        for (int i = 0; i < 96; i++)
        {
            float angle = i * 2 * Mathf.PI / 96;
            foreach (float radius in new[] { 29f, 41f })
            {
                var curb = Shape("Curb", PrimitiveType.Cube, null,
                    new Vector3(radius * Mathf.Cos(angle), 0.03f, radius * Mathf.Sin(angle)),
                    new Vector3(0.65f, 0.05f, 2.3f), i % 2 == 0 ? white : red);
                curb.transform.rotation = Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0);
            }
        }
        for (int i = 0; i < 12; i++)
            Shape("StartGrid", PrimitiveType.Cube, null, new Vector3(30 + i * 0.85f, 0.012f, 0), new Vector3(0.75f, 0.02f, 0.5f), i % 2 == 0 ? white : dark);

        var kartObject = new GameObject("Kart"); kartObject.SetActive(false);
        var body = kartObject.AddComponent<Rigidbody>(); body.mass = 220; body.linearDamping = 0; body.angularDamping = 0.5f;
        body.interpolation = RigidbodyInterpolation.Interpolate; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var box = kartObject.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.17f, 0);
        box.size = new Vector3(1.1f, 0.3f, 1.8f); box.sharedMaterial = friction;
        Shape("Chassis", PrimitiveType.Cube, kartObject.transform, box.center, box.size, red);
        Shape("Seat", PrimitiveType.Cube, kartObject.transform, new Vector3(0, 0.42f, -0.20f), new Vector3(0.48f, 0.25f, 0.52f), dark);
        var back = Shape("SeatBack", PrimitiveType.Cube, kartObject.transform, new Vector3(0, 0.60f, -0.47f), new Vector3(0.48f, 0.42f, 0.12f), dark);
        back.transform.localRotation = Quaternion.Euler(-12, 0, 0);
        Shape("EngineHousing", PrimitiveType.Cube, kartObject.transform, new Vector3(0.27f, 0.45f, -0.68f), new Vector3(0.35f, 0.29f, 0.35f), metal);
        var wheels = new Transform[4]; string[] names = { "FrontLeftWheelPoint", "FrontRightWheelPoint", "RearLeftWheelPoint", "RearRightWheelPoint" };
        for (int i = 0; i < 4; i++)
        {
            wheels[i] = new GameObject(names[i]).transform; wheels[i].SetParent(kartObject.transform, false);
            wheels[i].localPosition = new Vector3(i % 2 == 0 ? -0.55f : 0.55f, 0, i < 2 ? 0.7f : -0.7f);
            var tyre = Shape("WheelVisual", PrimitiveType.Cylinder, wheels[i], new Vector3(0, 0.3f, 0), new Vector3(0.6f, 0.1f, 0.6f), dark);
            tyre.transform.localRotation = Quaternion.Euler(0, 0, 90);
            var hub = Shape("Hub", PrimitiveType.Cylinder, wheels[i], new Vector3(i % 2 == 0 ? -0.105f : 0.105f, 0.3f, 0), new Vector3(0.30f, 0.015f, 0.30f), metal);
            hub.transform.localRotation = Quaternion.Euler(0, 0, 90);
        }
        var engine = kartObject.AddComponent<KartEngine>(); var kart = kartObject.AddComponent<KartController>();
        Set(kart, "_engine", engine); Set(kart, "_moveActionRef", moveRef); Set(kart, "_handbrakeActionRef", brakeRef);
        string[] fields = { "_frontLeftWheel", "_frontRightWheel", "_rearLeftWheel", "_rearRightWheel" };
        for (int i = 0; i < 4; i++) Set(kart, fields[i], wheels[i]);
        kartObject.SetActive(true);
        var prefab = PrefabUtility.SaveAsPrefabAsset(kartObject, PrefabPath);
        UnityEngine.Object.DestroyImmediate(kartObject);
        kartObject = (GameObject)PrefabUtility.InstantiatePrefab(prefab); kartObject.transform.position = new Vector3(35, 0, 0);
        body = kartObject.GetComponent<Rigidbody>(); kart = kartObject.GetComponent<KartController>();

        var gates = new Gate[8];
        for (int i = 0; i < 8; i++)
        {
            float angle = (i + 1) * Mathf.PI / 4;
            var root = new GameObject("Checkpoint" + (i + 1));
            root.transform.position = new Vector3(35 * Mathf.Cos(angle), 1.5f, 35 * Mathf.Sin(angle));
            root.transform.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(angle), 0, Mathf.Cos(angle)));
            var parts = new Renderer[3];
            parts[0] = Shape("Left", PrimitiveType.Cube, root.transform, new Vector3(-5.125f, 0, 0), new Vector3(0.25f, 3.25f, 0.25f), white, true).GetComponent<Renderer>();
            parts[1] = Shape("Right", PrimitiveType.Cube, root.transform, new Vector3(5.125f, 0, 0), new Vector3(0.25f, 3.25f, 0.25f), white, true).GetComponent<Renderer>();
            parts[2] = Shape("Top", PrimitiveType.Cube, root.transform, new Vector3(0, 1.625f, 0), new Vector3(10, 0.25f, 0.25f), white, true).GetComponent<Renderer>();
            // No bottom bar: include a small strip below the floor in the trigger.
            // The physical posts/top still define the 10 x 3 metre opening.
            var trigger = root.AddComponent<BoxCollider>(); trigger.size = new Vector3(10, 3.2f, 0.5f); trigger.isTrigger = true;
            gates[i] = root.AddComponent<Gate>(); Set(gates[i], "_frame", parts);
            var label = new GameObject("Number").AddComponent<TextMesh>(); label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(-4.3f, 2.15f, -0.16f); label.text = (i + 1).ToString();
            label.fontSize = 64; label.characterSize = 0.16f; label.anchor = TextAnchor.MiddleCenter;
        }
        var course = new GameObject("CheckpointCourse").AddComponent<GateCourse>();
        Set(course, "_vehicle", body); Set(course, "_gates", gates);
        Set(kartObject.AddComponent<DroneFrameContact>(), "_course", course);
        var telemetry = new GameObject("Telemetry").AddComponent<KartTelemetry>();
        Set(telemetry, "_kart", kart); Set(telemetry, "_course", course);
        var camera = new GameObject("Main Camera").AddComponent<Camera>(); camera.tag = "MainCamera";
        camera.fieldOfView = 60; camera.farClipPlane = 1500; camera.backgroundColor = RenderSettings.fogColor;
        camera.gameObject.AddComponent<AudioListener>();
        Set(camera.gameObject.AddComponent<KartPresentation>(), "_kart", kartObject.transform);
        camera.transform.position = kartObject.transform.position + new Vector3(0, 3.4f, -6.4f);
        camera.transform.LookAt(kartObject.transform.position + Vector3.up * 0.6f);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath)
            .Concat(new[] { new EditorBuildSettingsScene(ScenePath, true) }).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("KART BUILD COMPLETE");
    }

    private static Material Material(string name, Color color)
    {
        var m = new Material(Shader.Find("Standard")) { name = name, color = color };
        m.SetFloat("_Glossiness", 0.25f); AssetDatabase.CreateAsset(m, Root + "/Materials/" + name + ".mat"); return m;
    }

    private static GameObject Shape(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 size, Material material, bool collider = false)
    {
        var o = GameObject.CreatePrimitive(type); o.name = name; o.transform.SetParent(parent, false);
        o.transform.localPosition = position; o.transform.localScale = size; o.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>()); return o;
    }

    internal static void Set(object target, string name, object value)
    {
        FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null) throw new MissingFieldException(target.GetType().Name, name);
        field.SetValue(target, value); EditorUtility.SetDirty((UnityEngine.Object)target);
    }
}
