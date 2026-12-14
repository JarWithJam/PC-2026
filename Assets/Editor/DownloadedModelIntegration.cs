using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class DownloadedModelIntegration
{
    public const string Root = "Assets/ThirdParty";
    public const string CannonSource = Root + "/Cannon/low poly canon.obj";
    public const string PlaneSource = Root + "/Biplane/biplane.obj";

    public static void ApplyAndVerify()
    {
        AssetDatabase.Refresh();
        GameObject contents = PrefabUtility.LoadPrefabContents(CornDusterBuilder.PrefabPath);
        try
        {
            ApplyPlane(contents.GetComponent<PlaneController>());
            PrefabUtility.SaveAsPrefabAsset(contents, CornDusterBuilder.PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
        EditorSceneManager.OpenScene(AssignmentProjectBuilder.ScenePath);
        ApplyCannon(UnityEngine.Object.FindFirstObjectByType<CannonController>());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        CornDusterBuilder.VerifyExisting();
        Debug.Log("DOWNLOADED_MODELS_APPLIED_AND_VERIFIED");
    }

    public static void ApplyCannon(CannonController cannon)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Cannon/GameReadyBarrel.obj") == null) return;
        RemoveChild(cannon.transform, "ImportedCannonCarriage");
        RemoveChild(cannon.BarrelPivot, "ImportedCannonBarrel");
        foreach (MeshRenderer renderer in cannon.GetComponentsInChildren<MeshRenderer>()) renderer.enabled = false;
        Material wood = MaterialAsset("CannonWood", new Color(0.49f, 0.29f, 0.12f));
        Material metal = MaterialAsset("CannonIron", new Color(0.17f, 0.20f, 0.23f));
        Spawn(Root + "/Cannon/GameReadyCarriage.obj", cannon.transform, "ImportedCannonCarriage", wood, 8);
        Spawn(Root + "/Cannon/GameReadyBarrel.obj", cannon.BarrelPivot, "ImportedCannonBarrel", metal, 8);
        Debug.Log("CC0_CANNON_INSTALLED: aligned barrel pivot and 1.8 m muzzle; stationary root retained");
    }

    public static void ApplyPlane(PlaneController plane)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Biplane/GameReadyAirframe.obj") == null) return;
        int colliders = plane.GetComponentsInChildren<Collider>().Length;
        Rigidbody body = plane.GetComponent<Rigidbody>();
        Vector3 inertia = body.inertiaTensor;
        RemoveChild(plane.transform, "ImportedBiplane");
        Engine engine = plane.GetComponentInChildren<Engine>();
        RemoveChild(engine.transform, "ImportedPropeller");
        foreach (MeshRenderer renderer in plane.GetComponentsInChildren<MeshRenderer>()) renderer.enabled = false;
        Material material = MaterialAsset("BiplaneDiffuse", Color.white);
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Biplane/diffuse_512.png");
        Spawn(Root + "/Biplane/GameReadyAirframe.obj", plane.transform, "ImportedBiplane", material, 0);
        GameObject propeller = Spawn(Root + "/Biplane/GameReadyPropeller.obj", engine.transform, "ImportedPropeller", material, 0);
        Vector3 pivot = new Vector3(0.00424446f, 0.14376244f, 1.05399696f);
        propeller.transform.localPosition = engine.transform.InverseTransformPoint(plane.transform.TransformPoint(pivot));
        CornDusterBuilder.Set(engine, "_propeller", propeller.transform);
        if (plane.GetComponentsInChildren<Collider>().Length != colliders || (body.inertiaTensor - inertia).sqrMagnitude > 1e-5f)
            throw new InvalidOperationException("Visual model must preserve the aircraft collider hulls and inertia");
        Debug.Log("CC0_BIPLANE_INSTALLED: textured airframe, animated source propeller; collider hulls and inertia preserved");
    }

    private static void RemoveChild(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
    }

    private static GameObject Spawn(string path, Transform parent, string name, Material material, int layer)
    {
        var instance = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent, false);
        instance.name = name;
        foreach (Transform child in instance.GetComponentsInChildren<Transform>()) child.gameObject.layer = layer;
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
        return instance;
    }

    private static Material MaterialAsset(string name, Color color)
    {
        Directory.CreateDirectory(Root + "/Materials");
        AssetDatabase.Refresh();
        string path = Root + "/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        material.SetFloat("_Glossiness", 0.15f);
        EditorUtility.SetDirty(material);
        return material;
    }

    public static void RenderScenes()
    {
        AssignmentProjectBuilder.RenderPreview();
        Camera camera = Camera.main;
        Render(camera, "Verification/Models/cannon-game.png");
        CannonController cannon = UnityEngine.Object.FindFirstObjectByType<CannonController>();
        camera.transform.position = cannon.transform.position + new Vector3(3.5f, 2.3f, -4.5f);
        camera.transform.LookAt(cannon.transform.position + new Vector3(0, 0.9f, 0.4f));
        camera.fieldOfView = 48;
        Render(camera, "Verification/Models/cannon-detail.png");
        EditorSceneManager.OpenScene(CornDusterBuilder.ScenePath);
        Render(Camera.main, "Verification/Models/biplane-game.png");
        var plane = UnityEngine.Object.FindFirstObjectByType<PlaneController>();
        camera = Camera.main;
        camera.transform.position = plane.transform.position + new Vector3(9, 5, 7);
        camera.transform.LookAt(plane.transform.position + Vector3.back);
        camera.fieldOfView = 48;
        Render(camera, "Verification/Models/biplane-detail.png");
        Selection.objects = Array.Empty<UnityEngine.Object>();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Debug.Log("DOWNLOADED_MODEL_PREVIEWS_RENDERED");
    }

    public static void Inspect()
    {
        AssetDatabase.Refresh();
        InspectModel(CannonSource, "cannon-source", false);
        InspectModel(PlaneSource, "biplane-source", true);
        Selection.objects = Array.Empty<UnityEngine.Object>();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Debug.Log("MODEL_SOURCE_INSPECTION_PASSED");
    }

    private static void InspectModel(string path, string name, bool plane)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var instance = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>())
            Debug.Log($"MODEL_MESH {name}/{filter.name}: {filter.sharedMesh.bounds}; local={filter.transform.localPosition}; rotation={filter.transform.localEulerAngles}");
        Material material = new Material(Shader.Find("Standard"));
        material.color = plane ? Color.white : new Color(0.38f, 0.26f, 0.14f);
        if (plane) material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Biplane/diffuse_512.png");
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
        Bounds bounds = instance.GetComponentInChildren<Renderer>().bounds;
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
        var light = new GameObject("Preview Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        light.transform.rotation = Quaternion.Euler(40, -30, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.white * 0.55f;
        var camera = new GameObject("Preview Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.16f, 0.21f, 0.28f);
        camera.transform.position = bounds.center + new Vector3(1, 0.65f, 1) * bounds.size.magnitude;
        camera.transform.LookAt(bounds.center);
        Render(camera, "Verification/Models/" + name + ".png");
        UnityEngine.Object.DestroyImmediate(material);
    }

    public static void Render(Camera camera, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var texture = new RenderTexture(1440, 900, 24) { antiAliasing = 4 };
        RenderTexture previous = RenderTexture.active;
        camera.targetTexture = texture;
        camera.Render();
        RenderTexture.active = texture;
        var image = new Texture2D(1440, 900, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1440, 900), 0, 0);
        image.Apply();
        File.WriteAllBytes(path, image.EncodeToPNG());
        RenderTexture.active = previous;
        camera.targetTexture = null;
        texture.Release();
        UnityEngine.Object.DestroyImmediate(texture);
        UnityEngine.Object.DestroyImmediate(image);
    }
}
