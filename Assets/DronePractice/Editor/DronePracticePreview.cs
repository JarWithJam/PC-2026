using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DronePracticePreview
{
    public static void BuildVerifyAndRender()
    {
        DronePracticeBuilder.BuildAndVerify();
        Render();
    }

    public static void Render()
    {
        EditorSceneManager.OpenScene(DronePracticeBuilder.ScenePath);
        var demo = UnityEngine.Object.FindFirstObjectByType<GimblLock>(FindObjectsInactive.Include);
        var session = UnityEngine.Object.FindFirstObjectByType<DronePracticeSession>();
        session.Demonstration.gameObject.SetActive(true);
        session.Drone.gameObject.SetActive(false);
        GameObject.Find("FlightArea").transform.Find("FlightMarkers").gameObject.SetActive(false);
        Camera.main.transform.position = new Vector3(0, 7, -13.2f);
        Camera.main.transform.LookAt(new Vector3(0, 2.7f, 0));
        demo.ResetBoth();
        DownloadedModelIntegration.Render(Camera.main, "Verification/DronePractice/comparison.png");
        demo.ShowLock(); demo.SetAngles(30, 90, 0);
        DownloadedModelIntegration.Render(Camera.main, "Verification/DronePractice/gimbal-lock.png");
        session.Demonstration.gameObject.SetActive(false);
        session.Drone.gameObject.SetActive(true);
        GameObject.Find("FlightArea").transform.Find("FlightMarkers").gameObject.SetActive(true);
        session.Course.ResetCourse();
        var camera = Camera.main;
        camera.transform.position = session.Drone.position + new Vector3(0, 2, -4.5f);
        camera.transform.LookAt(session.Drone.position + new Vector3(0, 0.35f, 2));
        DownloadedModelIntegration.Render(camera, "Verification/DronePractice/flight.png");
        camera.transform.position = new Vector3(13, 14, -8);
        camera.transform.LookAt(new Vector3(0, 2, 35));
        DownloadedModelIntegration.Render(camera, "Verification/DronePractice/course-overview.png");
        camera.transform.position = session.Drone.position + new Vector3(1.1f, 0.9f, 1.2f);
        camera.transform.LookAt(session.Drone.position);
        DownloadedModelIntegration.Render(camera, "Verification/DronePractice/drone-model.png");
        Selection.objects = Array.Empty<UnityEngine.Object>();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Debug.Log("DRONE_PREVIEWS_RENDERED");
    }
}
