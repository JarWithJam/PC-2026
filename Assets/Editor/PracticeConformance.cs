using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PracticeConformance
{
    public static void BuildAndVerify()
    {
        CornDusterBuilder.Build();
        VerifyAll();
    }

    public static void VerifyAll()
    {
        var results = new List<string>();
        foreach (var scene in EditorBuildSettings.scenes.Where(x => x.enabled))
        {
            EditorSceneManager.OpenScene(scene.path);
            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) != 0)
                        throw new Exception("Missing script: " + scene.path + "/" + child.name);
            results.Add("PASS: All active and inactive script references resolve in " + scene.path);
        }
        EditorSceneManager.OpenScene(CornDusterBuilder.ScenePath);
        var plane = UnityEngine.Object.FindFirstObjectByType<PlaneController>();
        var fields = new SerializedObject(plane);
        if (fields.FindProperty("_initialSpeed").floatValue != 0 || fields.FindProperty("_initialThrottle").floatValue != 0
            || plane.transform.position.y > 2)
            throw new Exception("Aircraft must start at rest on the runway");
        var runway = GameObject.Find("Runway").GetComponent<Collider>();
        var wheels = plane.GetComponentsInChildren<Collider>().Where(x => x.name == "MainWheel" || x.name == "TailWheel").ToArray();
        Physics.SyncTransforms();
        if (wheels.Length != 3 || wheels.Any(x => x.sharedMaterial == null || x.sharedMaterial.dynamicFriction > 0.1f || x.sharedMaterial.bounciness != 0))
            throw new Exception("All three wheels need suitable contact materials");
        if (wheels.Any(x => Mathf.Abs(x.bounds.min.y - runway.bounds.max.y) > 0.04f))
            throw new Exception("Aircraft wheel geometry must sit at the runway height");
        results.Add("PASS: All three wheels start at runway height with low-friction non-bouncing contacts");
        float visibleMinimum = float.PositiveInfinity;
        foreach (var filter in plane.transform.Find("ImportedBiplane").GetComponentsInChildren<MeshFilter>())
            foreach (Vector3 vertex in filter.sharedMesh.vertices)
                visibleMinimum = Mathf.Min(visibleMinimum, filter.transform.TransformPoint(vertex).y);
        if (Mathf.Abs(visibleMinimum - runway.bounds.max.y) > 0.03f)
            throw new Exception("Visible aircraft model must also touch the runway: y=" + visibleMinimum);
        results.Add("PASS: Actual imported visible wheel geometry touches the runway within 3 cm");
        results.Add("PASS: Serialized start and reset settings specify zero speed and throttle");
        AssignmentVerification.RunAll();
        CornDusterVerification.RunAll();
        DronePracticeVerification.RunAll();
        typeof(PackageScriptIntegration).GetMethod("VerifyPackageIntegration", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
        Directory.CreateDirectory("Verification/Conformance_20261203");
        File.WriteAllLines("Verification/Conformance_20261203/scene-checks.txt", results);
        Selection.objects = Array.Empty<UnityEngine.Object>();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Debug.Log("ALL_PRACTICES_CONFORMANCE_CHECKS_PASSED");
    }

    public static void BuildVerifyRender()
    {
        BuildAndVerify();
        RenderAircraft();
    }

    public static void RenderAircraft()
    {
        CornDusterBuilder.RenderPreview();
        EditorSceneManager.OpenScene(CornDusterBuilder.ScenePath);
        var plane = UnityEngine.Object.FindFirstObjectByType<PlaneController>();
        Camera camera = Camera.main;
        camera.transform.position = plane.transform.position + new Vector3(8, 3, 5);
        camera.transform.LookAt(plane.transform.position + Vector3.up * 0.25f);
        camera.fieldOfView = 48;
        DownloadedModelIntegration.Render(camera, "Verification/Conformance_20261203/ground-parking.png");
        Selection.objects = Array.Empty<UnityEngine.Object>();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }
}
