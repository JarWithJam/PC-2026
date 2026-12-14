using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DronePracticeVerification
{
    public static void RunAll()
    {
        EditorSceneManager.OpenScene(DronePracticeBuilder.ScenePath);
        var results = new List<string>();
        var demo = UnityEngine.Object.FindFirstObjectByType<GimblLock>(FindObjectsInactive.Include);
        Check(demo != null && demo.PitchTransform.parent == demo.YawTransform && demo.RollTransform.parent == demo.PitchTransform,
            "Nested yaw -> pitch -> roll hierarchy", results);
        demo.ResetBoth();
        Check(Quaternion.Angle(demo.LeftArrow.rotation, Quaternion.identity) < 0.01f
            && Quaternion.Angle(demo.RightRoot.rotation, Quaternion.identity) < 0.01f, "Both systems reset to identity", results);
        demo.SetAngles(35, 24, -17);
        Quaternion expected = Quaternion.AngleAxis(35, Vector3.up) * Quaternion.AngleAxis(24, Vector3.right) * Quaternion.AngleAxis(-17, Vector3.forward);
        Check(Quaternion.Angle(demo.LeftArrow.rotation, expected) < 0.05f, "Euler hierarchy equals Ry * Rx * Rz", results);
        demo.ShowLock();
        Check(demo.IsGimbalLocked && demo.AxisAlignment > 0.9999f, "Pitch +90 aligns yaw and roll axes", results);
        Quaternion before = demo.Orientation;
        demo.SetAngles(30, 90, 0);
        Check(Quaternion.Angle(demo.Orientation, before * Quaternion.AngleAxis(30, Vector3.up)) < 0.05f,
            "Quaternion local yaw uses current object axes with correct multiplication order", results);
        Check(Quaternion.Angle(demo.RightRoot.rotation, demo.LeftArrow.rotation) > 20,
            "Quaternion control remains independent at the Euler singularity", results);
        demo.SetMode(GimblLock.RightMode.EulerMode);
        Check(Quaternion.Angle(demo.RightRoot.rotation, demo.LeftArrow.rotation) < 0.01f, "Right Euler mode reproduces the nested system", results);
        demo.SetMode(GimblLock.RightMode.QuaternionMode);
        demo.ResetBoth(); demo.SetAngles(0, -90, 0);
        Check(demo.IsGimbalLocked, "Pitch -90 also aligns the two axes", results);
        foreach (float pitch in new[] { -90f, 90f })
        {
            demo.ResetBoth(); demo.SetAngles(0, pitch, 0);
            Quaternion initial = demo.Orientation;
            demo.SetAngles(17, pitch, 0);
            Check(Quaternion.Angle(demo.Orientation, initial * Quaternion.AngleAxis(17, Vector3.up)) < 0.05f,
                "Independent local yaw remains correct at pitch " + pitch, results);
        }
        demo.ResetBoth();
        Quaternion reference = Quaternion.identity;
        for (int i = 0; i < 1200; i++)
        {
            float dy = Mathf.Sin(i * 0.3f) * 2, dp = Mathf.Cos(i * 0.17f) * 1.5f, dr = 0.8f;
            reference = (reference * Quaternion.AngleAxis(dr, Vector3.forward)
                * Quaternion.AngleAxis(dp, Vector3.right) * Quaternion.AngleAxis(dy, Vector3.up)).normalized;
            Vector3 a = demo.Angles; demo.SetAngles(a.x + dy, a.y + dp, a.z + dr);
        }
        Check(Quaternion.Angle(reference, demo.Orientation) < 0.1f,
            "Mixed-axis rotations match an independent local-space reference across multiple full turns", results);
        for (int i = 0; i < 6000; i++)
        {
            Vector3 a = demo.Angles; demo.SetAngles(a.x + 0.7f, a.y - 0.3f, a.z + 0.4f);
        }
        Quaternion q = demo.Orientation;
        Check(Mathf.Abs(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w - 1) < 0.00001f,
            "6000 accumulated steps retain a unit quaternion", results);
        Check(Quaternion.Angle(GimblLock.Normalized(new Quaternion(0, 0, 0, 0)), Quaternion.identity) < 0.01f,
            "Zero quaternion is guarded", results);
        var session = UnityEngine.Object.FindFirstObjectByType<DronePracticeSession>();
        Check(session.Drone.GetComponent<SimulationCourse.DroneLift>() != null
            && session.Drone.GetComponent<SimulationCourse.DroneManualAttitude>() != null
            && session.Drone.GetComponent<SimulationCourse.DroneAutoLevel>() != null
            && session.Drone.GetComponent<BoxCollider>() != null && !session.Drone.isKinematic && session.Drone.useGravity,
            "Flight drone uses all three complete SimulationCourse controllers on one dynamic Rigidbody", results);
        Check(session.Drone.GetComponentsInChildren<Rigidbody>().Length == 1
            && session.Drone.GetComponent<DroneLift>() == null && session.Drone.GetComponent<DroneManualAltitude>() == null,
            "Only one Rigidbody and no duplicate legacy force controllers", results);
        Check(session.Drone.transform.Find("DroneModel/Nose").localPosition.z > 0
            && session.Drone.transform.Find("DroneModel/Body").localScale == new Vector3(0.45f, 0.12f, 0.45f)
            && Enumerable.Range(0, 4).All(i => session.Drone.transform.Find("DroneModel/Rotor" + i) != null),
            "Course model: cube body, four rotor discs, red forward nose", results);
        Check(session.Course.Total >= 5 && session.Course.Gates.Select(g => g.transform.position.y).Distinct().Count() >= 3,
            "At least five gates with different opening heights", results);
        foreach (var gate in session.Course.Gates)
        {
            Check(gate.GetComponent<BoxCollider>().isTrigger && gate.GetComponent<BoxCollider>().size == new Vector3(5, 4, 0.5f)
                && gate.GetComponentsInChildren<BoxCollider>().Count(c => !c.isTrigger) == 4,
                "Gate " + gate.name + " has a 5 by 4 opening and four solid crossbars", results);
        }
        Check(demo.LeftArrow.GetComponentsInChildren<LineRenderer>().Length == 0
            && demo.YawTransform.GetComponentsInChildren<LineRenderer>().Length >= 6
            && demo.LeftArrow.Find("Shaft") != null, "Game-view rings, axes, and arrow belong to the correct transforms", results);
        Check(EditorBuildSettings.scenes.Count(s => s.enabled) == 3
            && EditorBuildSettings.scenes[0].path == "Assets/Scenes/Assignment01_TargetShooting.unity"
            && EditorBuildSettings.scenes[1].path == "Assets/Scenes/Assignment02_CornDuster.unity"
            && EditorBuildSettings.scenes[2].path == DronePracticeBuilder.ScenePath, "Previous scenes preserved and drone appended to build list", results);
        demo.ResetBoth();
        Directory.CreateDirectory("Verification/DronePractice");
        File.WriteAllLines("Verification/DronePractice/edit-mode.txt", results);
        Debug.Log("DRONE_EDIT_CHECKS_PASSED: " + results.Count);
    }

    private static void Check(bool condition, string description, List<string> results)
    {
        if (!condition) throw new InvalidOperationException(description);
        results.Add("PASS: " + description);
    }
}
