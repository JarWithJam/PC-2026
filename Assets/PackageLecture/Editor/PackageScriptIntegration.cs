using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LectureOne;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PackageScriptIntegration
{
    public static void InstallAndVerify()
    {
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(AssignmentProjectBuilder.ScenePath);
        // Persist FormerlySerializedAs migration of the package base-class draw fields.
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        GameObject prefab = PrefabUtility.LoadPrefabContents(CornDusterBuilder.PrefabPath);
        try
        {
            InstallPlaneVisualizers(prefab.GetComponent<PlaneController>());
            PrefabUtility.SaveAsPrefabAsset(prefab, CornDusterBuilder.PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        AssetDatabase.SaveAssets();
        CornDusterBuilder.VerifyExisting();
        VerifyPackageIntegration();
        Selection.objects = Array.Empty<UnityEngine.Object>();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Debug.Log("USER_PACKAGE_SCRIPTS_INSTALLED_AND_VERIFIED");
    }

    public static void InstallPlaneVisualizers(PlaneController plane)
    {
        AddVisualizer(plane.gameObject);
        foreach (WingAerodynamics wing in plane.GetComponentsInChildren<WingAerodynamics>()) AddVisualizer(wing.gameObject);
        foreach (TailAerodynamics tail in plane.GetComponentsInChildren<TailAerodynamics>()) AddVisualizer(tail.gameObject);
        AddVisualizer(plane.GetComponentInChildren<Engine>().gameObject);
        if (plane.GetComponent<FlightForceDisplay>() == null) plane.gameObject.AddComponent<FlightForceDisplay>();
    }

    private static void AddVisualizer(GameObject go)
    {
        ForceVisualizer visualizer = go.GetComponent<ForceVisualizer>();
        if (visualizer == null) visualizer = go.AddComponent<ForceVisualizer>();
        var serialized = new SerializedObject(visualizer);
        serialized.FindProperty("_arrowScale").floatValue = 0.001f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void VerifyPackageIntegration()
    {
        var results = new List<string>();
        EditorSceneManager.OpenScene(AssignmentProjectBuilder.ScenePath);
        TrajectoryRenderer trajectory = UnityEngine.Object.FindFirstObjectByType<TrajectoryRenderer>();
        AssignmentProjectBuilder.InvokeAwake(trajectory);
        var fields = new SerializedObject(trajectory);
        Require(fields.FindProperty("_pointCount").intValue == 501 && Mathf.Abs(trajectory.TimeStep - 0.02f) < 1e-6f,
            "Existing 501 points and 0.02 s survive package field-name migration", results);
        Vector3 start = new Vector3(0, 30, 0), velocity = new Vector3(2, 10, 18);
        trajectory.DrawVacuum(start, velocity);
        LineRenderer line = trajectory.GetComponent<LineRenderer>();
        foreach (int i in new[] { 0, 25, 100, 500 })
        {
            float t = i * trajectory.TimeStep;
            Vector3 expected = start + t * velocity + Physics.gravity * (0.5f * t * t);
            if (Vector3.Distance(line.GetPosition(i), expected) > 1e-4f) throw new Exception("Package vacuum trajectory mismatch");
        }
        Require(line.positionCount == 501, "Complete package DrawVacuum produces the analytic parabola", results);

        EditorSceneManager.OpenScene(CornDusterBuilder.ScenePath);
        PlaneController plane = UnityEngine.Object.FindFirstObjectByType<PlaneController>();
        Rigidbody body = plane.GetComponent<Rigidbody>();
        body.linearVelocity = Vector3.forward * 26;
        foreach (WingAerodynamics wing in plane.GetComponentsInChildren<WingAerodynamics>()) wing.ApplyAerodynamics();
        foreach (TailAerodynamics tail in plane.GetComponentsInChildren<TailAerodynamics>()) tail.ApplyAerodynamics();
        FlightForceDisplay display = plane.GetComponent<FlightForceDisplay>();
        Vector3 beforeVelocity = body.linearVelocity;
        display.RefreshForces();
        ForceVisualizer[] visualizers = plane.GetComponentsInChildren<ForceVisualizer>();
        Require(visualizers.Length == 6 && visualizers.Sum(v => v.Forces.Count) == 10,
            "Package ForceVisualizer records wing/tail lift and drag, thrust and gravity", results);
        Force gravity = plane.GetComponent<ForceVisualizer>().Forces.Single();
        Require((gravity.Vector - Physics.gravity * body.mass).sqrMagnitude < 1e-6f,
            "Package Force stores the correct aircraft weight vector", results);
        WingAerodynamics firstWing = plane.GetComponentInChildren<WingAerodynamics>();
        Require((firstWing.GetComponent<ForceVisualizer>().Forces[0].Vector - firstWing.LiftForce).sqrMagnitude < 1e-6f,
            "Displayed wing vector agrees with the applied aerodynamics", results);
        display.RefreshForces();
        Require(visualizers.Sum(v => v.Forces.Count) == 10 && body.linearVelocity == beforeVelocity,
            "Refreshing Gizmos neither accumulates entries nor changes physical velocity", results);
        Directory.CreateDirectory("Verification/PackageScripts");
        File.WriteAllLines("Verification/PackageScripts/checks.txt", results);
        Debug.Log("USER_PACKAGE_BEHAVIOUR_CHECKS_PASSED: " + results.Count);
    }

    private static void Require(bool condition, string message, List<string> results)
    {
        if (!condition) throw new InvalidOperationException(message);
        results.Add("PASS: " + message);
    }
}
