using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Test-only virtual keyboard. It never sends input to the user's desktop.
[InitializeOnLoad]
public static class DronePracticePlayVerification
{
    private const string Active = "DroneGates.Check.Active", Phase = "DroneGates.Check.Phase", Passed = "DroneGates.Check.Passed";
    private static DronePracticeSession _session;
    private static Keyboard _keyboard;
    private static float _time, _startY, _pilotStart, _pitchPulse, _climbPulse;
    private static int _pilotFrame = -1;
    private static readonly List<string> Results = new List<string>(), Flight = new List<string>();
    private static readonly List<InputDevice> Disabled = new List<InputDevice>();
    private static InputSettings.BackgroundBehavior _background;
    private static InputSettings.EditorInputBehaviorInPlayMode _editorInput;
    private static bool _runInBackground, _configured;
    static DronePracticePlayVerification() { EditorApplication.update += Poll; }

    public static void Run()
    {
        EditorSceneManager.OpenScene(DronePracticeBuilder.ScenePath);
        SessionState.SetBool(Active, true); SessionState.SetBool(Passed, false); SessionState.SetInt(Phase, 0);
        SessionState.SetFloat("DroneGates.Check.Deadline", (float)EditorApplication.timeSinceStartup + 300);
        EditorApplication.isPlaying = true;
    }

    private static void Poll()
    {
        if (!SessionState.GetBool(Active, false)) return;
        int phase = SessionState.GetInt(Phase, 0);
        if (phase == 99)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool(Active, false); Selection.objects = Array.Empty<UnityEngine.Object>();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.Exit(SessionState.GetBool(Passed, false) ? 0 : 1); return;
        }
        try
        {
            Require(EditorApplication.timeSinceStartup < SessionState.GetFloat("DroneGates.Check.Deadline", 0), "Play test deadline");
            if (!EditorApplication.isPlaying || Time.time < 0.1f) return;
            if (phase == 0)
            {
                _session = UnityEngine.Object.FindFirstObjectByType<DronePracticeSession>();
                Check(_session.FlightMode && _session.Drone.gameObject.activeSelf && !_session.Demonstration.gameObject.activeSelf,
                    "Startup opens the gate task with the physical drone enabled");
                _background = InputSystem.settings.backgroundBehavior; _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
                _runInBackground = Application.runInBackground; _configured = true;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.runInBackground = true;
                foreach (InputDevice device in InputSystem.devices)
                    if (device is Keyboard && device.enabled) { Disabled.Add(device); InputSystem.DisableDevice(device); }
                _keyboard = InputSystem.AddDevice<Keyboard>(); _keyboard.MakeCurrent();
                _startY = _session.Drone.position.y; Press(); Next(1);
            }
            else if (phase == 1 && Elapsed(4))
            {
                Check(Mathf.Abs(_session.Drone.position.y - _startY) < 0.3f && Tilt < 3, "Four-second neutral hover: height drift < 0.3 m and tilt < 3 degrees");
                Capture("game-task");
                _startY = _session.Drone.position.y; Press(Key.Space); Next(2);
            }
            else if (phase == 2 && Elapsed(1))
            {
                Check(_session.Drone.position.y - _startY > 1, "Space raises the drone by more than one metre in one second");
                _session.ResetFlight(); Press(Key.LeftCtrl); Next(3);
            }
            else if (phase == 3 && Elapsed(0.4f))
            {
                Check(_session.Drone.linearVelocity.y < -1, "Left Ctrl reduces thrust and produces descent");
                _session.ResetFlight(); Press(Key.W); Next(4);
            }
            else if (phase == 4 && Elapsed(1))
            {
                Check(_session.Drone.position.z > 0.5f && LocalAngular.x > 0, "W pitches down and moves forward by more than 0.5 m");
                _session.ResetFlight(); Press(Key.A); Next(5);
            }
            else if (phase == 5 && Elapsed(0.6f))
            {
                Check(Tilt > 5 && LocalAngular.z > 0, "A produces a physical left roll exceeding five degrees"); Press(); Next(6);
            }
            else if (phase == 6 && Elapsed(4))
            {
                Check(Tilt < 3, "Source quaternion PD stabilizer returns the drone to under three degrees after four seconds");
                _session.ResetFlight(); Press(Key.E); Next(7);
            }
            else if (phase == 7 && Elapsed(0.5f))
            {
                Check(LocalAngular.y > 0.4f && Tilt < 3, "E yaws right while auto-level leaves yaw free"); _session.ResetFlight(); Press(Key.Q); Next(8);
            }
            else if (phase == 8 && Elapsed(0.5f))
            {
                Check(LocalAngular.y < -0.4f, "Q yaws left, matching the course script signs"); _session.ResetFlight(); Press(Key.T); Next(9);
            }
            else if (phase == 9 && Elapsed(0.12f))
            {
                Check(!_session.Stabilizer.enabled, "T disables the actual auto-level component"); Press(Key.A); Next(10);
            }
            else if (phase == 10 && Elapsed(0.6f)) { Press(); Next(11); }
            else if (phase == 11 && Elapsed(0.5f))
            {
                Check(Tilt > 15, "Without stabilization the released drone remains tilted"); Press(Key.R); Next(12);
            }
            else if (phase == 12 && Elapsed(0.15f))
            {
                Check(_session.Stabilizer.enabled && Tilt < 0.1f && _session.Drone.linearVelocity.magnitude < 0.05f,
                    "R restores the start, clears velocity, and enables stabilization");
                Press(); Fixture(1, new Vector3(0, 0, -2), Vector3.forward * 3); Next(13);
            }
            else if (phase == 13 && Elapsed(1.3f))
            {
                Check(_session.Course.Passed == 0 && _session.Course.Elapsed == 0, "Native crossing of gate 2 before gate 1 is ignored");
                Fixture(0, new Vector3(0, 0, 2), Vector3.back * 3); Next(14);
            }
            else if (phase == 14 && Elapsed(1.3f))
            {
                Check(_session.Course.Passed == 0, "Native reverse crossing is ignored");
                Fixture(0, new Vector3(0, 0, -0.65f), Vector3.forward * 0.15f); Next(15);
            }
            else if (phase == 15 && Elapsed(0.3f))
            {
                Check(_session.Course.Passed == 0, "Entering the trigger without completing the opening does not count");
                Fixture(0, new Vector3(2.28f, 0, -2), Vector3.forward * 3); Next(16);
            }
            else if (phase == 16 && Elapsed(0.8f))
            {
                Check(_session.Drone.position.z < _session.Course.Gates[0].transform.position.z,
                    "Native solid crossbar collision blocks an overlapping rotor envelope");
                // Continue the same trigger attempt after its physical contact, to test dirty rejection.
                var p = _session.Drone.position; p.x = 0; _session.Drone.position = p;
                _session.Drone.linearVelocity = Vector3.forward * 3; _session.Drone.rotation = Quaternion.identity;
                _session.Drone.angularVelocity = Vector3.zero; Physics.SyncTransforms(); Next(17);
            }
            else if (phase == 17 && Elapsed(1))
            {
                Check(_session.Course.Passed == 0 && _session.Course.RejectedPasses == 1,
                    "Completing an attempt after a real crossbar collision is rejected as unclean");
                RestoreFlight(); _session.ResetFlight(); _pilotStart = Time.time;
                Flight.Add("time,x,y,z,vx,vy,vz,tilt,passed"); Next(18);
            }
            else if (phase == 18)
            {
                Pilot();
                Require(Time.time - _pilotStart < 100, "Keyboard pilot timeout; passed=" + _session.Course.Passed);
                Require(_session.Drone.position.y > 0.4f && Tilt < 65, "Keyboard pilot stays airborne and upright");
                if (_session.Course.Finished)
                {
                    Press();
                    Check(_session.Course.Passed == 5 && _session.Course.RejectedPasses == 0,
                        "Uninterrupted native flight passes all five unequal-height gates using only virtual W/S and Space/Ctrl input, with no teleports or contacts");
                    Check(_session.Course.Elapsed > 10, "Course timer runs from first complete passage to last");
                    _startY = _session.Course.Elapsed; Next(19);
                }
            }
            else if (phase == 19 && Elapsed(0.3f))
            {
                Check(Mathf.Abs(_session.Course.Elapsed - _startY) < 0.001f, "Finish freezes the timer"); Press(Key.R); Next(20);
            }
            else if (phase == 20 && Elapsed(0.15f))
            {
                Check(_session.Course.Passed == 0 && _session.Course.Elapsed == 0 && _session.Course.RejectedPasses == 0,
                    "R resets progress, timer, and contact attempts"); Press(Key.Tab); Next(21);
            }
            else if (phase == 21 && Elapsed(0.15f))
            {
                Check(!_session.FlightMode && !_session.Drone.gameObject.activeSelf, "Tab preserves access to the quaternion comparison"); Press(Key.Digit1); Next(22);
                Capture("game-comparison");
            }
            else if (phase == 22 && Elapsed(0.15f))
            {
                Check(_session.Demonstration.IsGimbalLocked, "The old gimbal lock preset still works"); Press(Key.E); Next(23);
            }
            else if (phase == 23 && Elapsed(0.4f))
            {
                Check(Quaternion.Angle(_session.Demonstration.LeftArrow.rotation, _session.Demonstration.RightRoot.rotation) > 15,
                    "Quaternion and Euler controls remain independent at the singularity"); Press(Key.Tab); Next(24);
            }
            else if (phase == 24 && Elapsed(0.15f))
            {
                Check(_session.FlightMode && _session.Course.Passed == 0, "Tab returns to the gate course at the start");
                var hud = UnityEngine.Object.FindFirstObjectByType<DronePracticeHUD>();
                Check(hud.Telemetry.Length == 5 && !string.Join(" ", hud.Telemetry).Contains("NaN"), "HUD has finite flight telemetry");
                Finish(true, "DRONE_GATE_PLAY_CHECKS_PASSED");
            }
        }
        catch (Exception exception) { Finish(false, "FAIL: " + exception); }
    }

    private static float Tilt => Vector3.Angle(_session.Drone.transform.up, Vector3.up);
    private static Vector3 LocalAngular => _session.Drone.transform.InverseTransformDirection(_session.Drone.angularVelocity);
    private static void Fixture(int gate, Vector3 offset, Vector3 velocity)
    {
        _session.Drone.GetComponent<SimulationCourse.DroneLift>().enabled = false;
        _session.Drone.GetComponent<SimulationCourse.DroneManualAttitude>().enabled = false;
        _session.Stabilizer.enabled = false; _session.Drone.useGravity = false; _session.Drone.linearDamping = 0;
        _session.Drone.position = _session.Course.Gates[gate].transform.position + offset;
        _session.Drone.rotation = Quaternion.identity; _session.Drone.angularVelocity = Vector3.zero;
        _session.Drone.linearVelocity = velocity; Physics.SyncTransforms();
    }
    private static void RestoreFlight()
    {
        _session.Drone.GetComponent<SimulationCourse.DroneLift>().enabled = true;
        _session.Drone.GetComponent<SimulationCourse.DroneManualAttitude>().enabled = true;
        _session.Stabilizer.enabled = true; _session.Drone.useGravity = true; _session.Drone.linearDamping = 0.35f;
    }
    private static void Pilot()
    {
        if (_pilotFrame == Time.frameCount) return; _pilotFrame = Time.frameCount;
        var body = _session.Drone;
        float targetY = _session.Course.Gates[Mathf.Min(_session.Course.Passed, 4)].transform.position.y;
        float pitch = Mathf.Asin(Mathf.Clamp(-body.transform.forward.y, -1, 1));
        float desiredPitch = Mathf.Atan2(2.2f * (3f - body.linearVelocity.z), 9.81f);
        float pitchCommand = Mathf.Clamp((8 * desiredPitch + 4 * (desiredPitch - pitch) - 1.5f * LocalAngular.x) / 4, -1, 1);
        float vertical = 3.5f * (targetY - body.position.y) - 3f * body.linearVelocity.y;
        float climbCommand = Mathf.Clamp((vertical + 9.81f * (1f - body.transform.up.y)) / 7f, -1, 1);
        var keys = new List<Key>();
        Pulse(pitchCommand, ref _pitchPulse, Key.W, Key.S, keys);
        Pulse(climbCommand, ref _climbPulse, Key.Space, Key.LeftCtrl, keys);
        Press(keys.ToArray());
        Vector3 p = body.position, v = body.linearVelocity;
        Flight.Add(FormattableString.Invariant($"{Time.time - _pilotStart:F3},{p.x:F4},{p.y:F4},{p.z:F4},{v.x:F4},{v.y:F4},{v.z:F4},{Tilt:F3},{_session.Course.Passed}"));
    }
    private static void Pulse(float command, ref float integral, Key positive, Key negative, List<Key> keys)
    {
        integral += command;
        if (integral > 0.5f) { keys.Add(positive); integral -= 1; }
        else if (integral < -0.5f) { keys.Add(negative); integral += 1; }
    }
    private static void Press(params Key[] keys) { InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys)); }
    private static void Capture(string name)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        Directory.CreateDirectory("Verification/DronePractice");
        ScreenCapture.CaptureScreenshot("Verification/DronePractice/" + name + ".png");
    }
    private static void Next(int phase) { _time = Time.time; SessionState.SetInt(Phase, phase); }
    private static bool Elapsed(float time) => Time.time - _time >= time;
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Check(bool condition, string message) { Require(condition, message); Results.Add("PASS: " + message); }
    private static void Finish(bool success, string message)
    {
        if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
        foreach (InputDevice device in Disabled) if (device.added) InputSystem.EnableDevice(device);
        Disabled.Clear();
        if (_configured)
        {
            InputSystem.settings.backgroundBehavior = _background; InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
            Application.runInBackground = _runInBackground;
        }
        Results.Add(message); Directory.CreateDirectory("Verification/DronePractice");
        File.WriteAllLines("Verification/DronePractice/play-mode.txt", Results);
        File.WriteAllLines("Verification/DronePractice/keyboard-course.csv", Flight);
        Debug.Log(message); SessionState.SetBool(Passed, success); SessionState.SetInt(Phase, 99);
        EditorApplication.isPlaying = false;
    }
}
