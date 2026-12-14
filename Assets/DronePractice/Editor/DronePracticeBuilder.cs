using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class DronePracticeBuilder
{
    public const string Root = "Assets/DronePractice";
    public const string ScenePath = "Assets/Scenes/Practice_DroneQuaternions.unity";
    public const string PrefabPath = Root + "/Prefabs/Drone.prefab";
    private static Material _red, _green, _blue, _gold, _cyan, _dark, _white, _ring;

    [MenuItem("Practices/Build drone gate course")]
    public static void Build()
    {
        Directory.CreateDirectory(Root + "/Materials");
        Directory.CreateDirectory(Root + "/Prefabs");
        AssetDatabase.Refresh();
        _red = Material("PitchRed", new Color(1, 0.23f, 0.25f));
        _green = Material("YawGreen", new Color(0.25f, 0.95f, 0.54f));
        _blue = Material("RollBlue", new Color(0.25f, 0.48f, 1));
        _gold = Material("QuaternionGold", new Color(1, 0.7f, 0.16f));
        _cyan = Material("EulerCyan", new Color(0.18f, 0.72f, 0.91f));
        _dark = Material("Graphite", new Color(0.08f, 0.12f, 0.17f));
        _white = Material("RotorSilver", new Color(0.75f, 0.82f, 0.88f));
        _ring = Material("RingLine", Color.white, true);
        var ground = Material("Floor", new Color(0.11f, 0.16f, 0.22f));
        var grid = Material("Grid", new Color(0.20f, 0.29f, 0.36f));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Transform demoRoot = new GameObject("QuaternionComparison").transform;
        Transform leftRoot = Child("EulerRoot", demoRoot, new Vector3(-3.9f, 3.15f, 0));
        Transform yaw = Child("Yaw", leftRoot, Vector3.zero);
        Transform pitch = Child("Pitch", yaw, Vector3.zero);
        Transform roll = Child("Roll", pitch, Vector3.zero);
        Ring("YawRing", yaw, 2.2f, 1, _green.color);
        Ring("PitchRing", pitch, 1.92f, 0, _red.color);
        Ring("RollRing", roll, 1.63f, 2, _blue.color);
        Axis("YawAxis", yaw, Vector3.up, 2.45f, _green.color);
        Axis("PitchAxis", pitch, Vector3.right, 2.1f, _red.color);
        Axis("RollAxis", roll, Vector3.forward, 1.85f, _blue.color);
        Transform arrow = CreateArrow("LeftArrow", roll);
        CreateModel(arrow, _cyan);
        Transform rightRoot = Child("QuaternionDrone", demoRoot, new Vector3(3.9f, 3.15f, 0));
        CreateArrow("RightArrow", rightRoot);
        CreateModel(rightRoot, _gold);
        Axis("LocalX", rightRoot, Vector3.right, 2.1f, _red.color);
        Axis("LocalY", rightRoot, Vector3.up, 2.1f, _green.color);
        Axis("LocalZ", rightRoot, Vector3.forward, 2.1f, _blue.color);
        var demonstration = demoRoot.gameObject.AddComponent<GimblLock>();
        Set(demonstration, "_leftRoot", leftRoot); Set(demonstration, "_rightRoot", rightRoot);
        Set(demonstration, "_yawTransform", yaw); Set(demonstration, "_pitchTransform", pitch);
        Set(demonstration, "_rollTransform", roll); Set(demonstration, "_leftArrow", arrow);

        GameObject flightDrone = new GameObject("FlightDrone");
        var body = flightDrone.AddComponent<Rigidbody>();
        body.mass = 1f; body.linearDamping = 0.35f; body.angularDamping = 1f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.maxAngularVelocity = 4;
        var collision = flightDrone.AddComponent<BoxCollider>();
        // The collider includes the decorative rotor discs, so touching a frame is a collision.
        collision.size = new Vector3(0.9f, 0.15f, 0.9f);
        collision.center = new Vector3(0, 0.02f, 0);
        flightDrone.AddComponent<SimulationCourse.DroneLift>();
        flightDrone.AddComponent<SimulationCourse.DroneManualAttitude>();
        flightDrone.AddComponent<SimulationCourse.DroneAutoLevel>();
        CreateModel(flightDrone.transform, _white, true);
        var prefab = PrefabUtility.SaveAsPrefabAsset(flightDrone, PrefabPath);
        UnityEngine.Object.DestroyImmediate(flightDrone);
        flightDrone = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        flightDrone.transform.position = new Vector3(0, 2.5f, 0);
        body = flightDrone.GetComponent<Rigidbody>();

        Transform environment = new GameObject("FlightArea").transform;
        Shape("Ground", PrimitiveType.Cube, environment, new Vector3(0, -0.2f, 0), new Vector3(180, 0.4f, 180), ground, true);
        for (int i = -12; i <= 12; i++)
        {
            Shape("GridX", PrimitiveType.Cube, environment, new Vector3(i * 3, 0.007f, 0), new Vector3(0.018f, 0.012f, 72), grid);
            Shape("GridZ", PrimitiveType.Cube, environment, new Vector3(0, 0.007f, i * 3), new Vector3(72, 0.012f, 0.018f), grid);
        }
        foreach (float x in new[] { -3.9f, 3.9f })
        {
            Shape("DisplayBase", PrimitiveType.Cylinder, demoRoot, new Vector3(x, 0.08f, 0), new Vector3(5.3f, 0.08f, 5.3f), _dark);
            Ring("BaseRing", demoRoot, 2.6f, 1, x < 0 ? _cyan.color : _gold.color, new Vector3(x, 0.18f, 0));
        }
        Transform flightMarkers = Child("FlightMarkers", environment, Vector3.zero);
        var gates = new SimulationCourse.Gate[5];
        float[] heights = { 2.5f, 3.5f, 2.75f, 4f, 3f };
        for (int i = 0; i < gates.Length; i++)
        {
            Transform frame = Child("Frame" + (i + 1), flightMarkers, new Vector3(0, heights[i], 15 * (i + 1)));
            Renderer[] parts = {
                Shape("Left", PrimitiveType.Cube, frame, new Vector3(-2.625f, 0, 0), new Vector3(0.25f, 4.5f, 0.25f), _white, true).GetComponent<Renderer>(),
                Shape("Right", PrimitiveType.Cube, frame, new Vector3(2.625f, 0, 0), new Vector3(0.25f, 4.5f, 0.25f), _white, true).GetComponent<Renderer>(),
                Shape("Top", PrimitiveType.Cube, frame, new Vector3(0, 2.125f, 0), new Vector3(5, 0.25f, 0.25f), _white, true).GetComponent<Renderer>(),
                Shape("Bottom", PrimitiveType.Cube, frame, new Vector3(0, -2.125f, 0), new Vector3(5, 0.25f, 0.25f), _white, true).GetComponent<Renderer>() };
            var trigger = frame.gameObject.AddComponent<BoxCollider>();
            trigger.size = new Vector3(5, 4, 0.5f); trigger.isTrigger = true;
            gates[i] = frame.gameObject.AddComponent<SimulationCourse.Gate>();
            Set(gates[i], "_frame", parts);
            var number = Child("Number", frame, new Vector3(-2.2f, 2.65f, -0.15f)).gameObject.AddComponent<TextMesh>();
            number.text = (i + 1).ToString(); number.characterSize = 0.18f; number.fontSize = 64;
            number.anchor = TextAnchor.MiddleCenter; number.color = Color.white;
        }
        var course = flightMarkers.gameObject.AddComponent<SimulationCourse.GateCourse>();
        Set(course, "_vehicle", body); Set(course, "_gates", gates);
        Set(flightDrone.AddComponent<SimulationCourse.DroneFrameContact>(), "_course", course);
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.2f; sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(45, -35, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.7f, 0.8f);
        RenderSettings.fog = true; RenderSettings.fogColor = new Color(0.075f, 0.12f, 0.18f);
        RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 40; RenderSettings.fogEndDistance = 130;
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera"; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = RenderSettings.fogColor;
        camera.fieldOfView = 48; camera.nearClipPlane = 0.15f; camera.farClipPlane = 220;
        camera.transform.position = new Vector3(0, 7, -13.2f);
        camera.transform.LookAt(new Vector3(0, 2.7f, 0));
        camera.gameObject.AddComponent<AudioListener>();
        var follow = camera.gameObject.AddComponent<DronePracticeCamera>(); Set(follow, "_target", flightDrone.transform);
        var session = new GameObject("DronePracticeSession").AddComponent<DronePracticeSession>();
        Set(session, "_demonstration", demonstration); Set(session, "_demonstrationRoot", demoRoot.gameObject);
        Set(session, "_drone", body); Set(session, "_camera", follow);
        Set(session, "_flightMarkers", flightMarkers.gameObject);
        Set(session, "_course", course);
        Set(session.gameObject.AddComponent<DronePracticeHUD>(), "_session", session);
        flightDrone.SetActive(true);
        flightMarkers.gameObject.SetActive(true);
        demoRoot.gameObject.SetActive(false);
        course.ResetCourse();
        // Persist the task view in the editor as well as enabling it in Session.Awake.
        camera.transform.position = flightDrone.transform.position + new Vector3(0, 2f, -4.5f);
        camera.transform.LookAt(flightDrone.transform.position + new Vector3(0, 0.35f, 2f));
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("DRONE_PRACTICE_BUILT: " + ScenePath);
    }

    public static void BuildAndVerify()
    {
        Build(); DronePracticeVerification.RunAll(); CornDusterBuilder.VerifyExisting();
        Debug.Log("DRONE_BUILD_AND_PREVIOUS_SCENES_PASSED");
    }

    public static void Set(object target, string field, object value)
    {
        FieldInfo info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
        if (info == null) throw new MissingFieldException(target.GetType().Name, field);
        info.SetValue(target, value);
        EditorUtility.SetDirty((UnityEngine.Object)target);
    }

    private static Transform CreateArrow(string name, Transform parent)
    {
        Transform root = Child(name, parent, Vector3.zero);
        // В исходном фрагменте shaft был дочерним parent, а не возвращаемого root.
        Shape("Shaft", PrimitiveType.Cube, root, new Vector3(0, 0.10f, 1.1f), new Vector3(0.06f, 0.06f, 1.9f), _gold);
        Shape("ArrowHeadLeft", PrimitiveType.Cube, root, new Vector3(-0.16f, 0.1f, 1.97f), new Vector3(0.07f, 0.07f, 0.48f), _gold, false, new Vector3(0, -45, 0));
        Shape("ArrowHeadRight", PrimitiveType.Cube, root, new Vector3(0.16f, 0.1f, 1.97f), new Vector3(0.07f, 0.07f, 0.48f), _gold, false, new Vector3(0, 45, 0));
        return root;
    }

    private static void CreateModel(Transform parent, Material shell, bool powered = false)
    {
        Transform model = Child("DroneModel", parent, Vector3.zero);
        Shape("Body", PrimitiveType.Cube, model, Vector3.zero, new Vector3(0.45f, 0.12f, 0.45f), shell);
        Shape("Nose", PrimitiveType.Cube, model, new Vector3(0, 0, 0.3f), new Vector3(0.1f, 0.1f, 0.2f), _red);
        Transform[] rotors = new Transform[4];
        int index = 0;
        foreach (float x in new[] { -0.3f, 0.3f })
            foreach (float z in new[] { -0.3f, 0.3f })
            {
                Vector3 end = new Vector3(x, 0.08f, z);
                Transform arm = Shape("Arm", PrimitiveType.Cube, model, new Vector3(x * 0.5f, 0, z * 0.5f), new Vector3(0.04f, 0.035f, new Vector2(x, z).magnitude), _dark);
                arm.localRotation = Quaternion.LookRotation(end);
                Transform rotor = Shape("Rotor" + index, PrimitiveType.Cylinder, model, end, new Vector3(0.3f, 0.01f, 0.3f), _dark);
                Shape("Hub", PrimitiveType.Cylinder, rotor, Vector3.zero, new Vector3(0.16f, 1.2f, 0.16f), shell);
                rotors[index++] = rotor;
            }
        var visuals = model.gameObject.AddComponent<DroneRotorVisuals>();
        Set(visuals, "_rotors", rotors); Set(visuals, "_powered", powered);
        if (!powered) model.localScale = Vector3.one * 2.2f;
    }

    private static Transform Child(string name, Transform parent, Vector3 position)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false); child.localPosition = position; return child;
    }
    private static Transform Shape(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, bool collider = false, Vector3 rotation = default(Vector3))
    {
        var shape = GameObject.CreatePrimitive(type); shape.name = name; shape.transform.SetParent(parent, false);
        shape.transform.localPosition = position; shape.transform.localScale = scale; shape.transform.localEulerAngles = rotation;
        shape.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>());
        return shape.transform;
    }
    private static void Ring(string name, Transform parent, float radius, int axis, Color color, Vector3 offset = default(Vector3))
    {
        Vector3[] points = new Vector3[97];
        for (int i = 0; i < points.Length; i++)
        {
            float a = 2 * Mathf.PI * i / (points.Length - 1), c = Mathf.Cos(a) * radius, s = Mathf.Sin(a) * radius;
            points[i] = offset + (axis == 0 ? new Vector3(0, c, s) : axis == 1 ? new Vector3(c, 0, s) : new Vector3(c, s, 0));
        }
        Line(name, parent, points, color, 0.035f);
    }
    private static void Axis(string name, Transform parent, Vector3 direction, float length, Color color)
        => Line(name, parent, new[] { -direction * length, direction * length }, color, 0.018f);
    private static void Line(string name, Transform parent, Vector3[] points, Color color, float width)
    {
        var line = Child(name, parent, Vector3.zero).gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false; line.sharedMaterial = _ring; line.startColor = line.endColor = color;
        line.widthMultiplier = width; line.numCapVertices = 4; line.positionCount = points.Length; line.SetPositions(points);
    }
    private static Material Material(string name, Color color, bool unlit = false)
    {
        string path = Root + "/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find(unlit ? "Sprites/Default" : "Standard"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color; return material;
    }
}
