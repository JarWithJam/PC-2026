using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class CornDusterPlayVerification
{
    private const string Active = "Assignment02.Play.Active";
    private const string Phase = "Assignment02.Play.Phase";
    private const string Passed = "Assignment02.Play.Passed";
    private const string Deadline = "Assignment02.Play.Deadline";
    private static PlaneController _plane;
    private static PlaneHUD _hud;
    private static Keyboard _keyboard;
    private static float _phaseTime, _throttle;
    private static readonly List<string> Results = new List<string>();
    private static readonly List<InputDevice> Disabled = new List<InputDevice>();
    private static InputSettings.BackgroundBehavior _background;
    private static InputSettings.EditorInputBehaviorInPlayMode _editorInput;
    private static bool _runInBackground, _configured;
    private static Transform _sourcePropeller;
    private static Quaternion _propellerStartRotation;
    private static Vector3 _groundStart;
    private static readonly List<string> Takeoff = new List<string>();
    private static float _lastSample;

    static CornDusterPlayVerification() { EditorApplication.update += Poll; }

    public static void Run()
    {
        EditorSceneManager.OpenScene(CornDusterBuilder.ScenePath);
        SessionState.SetBool(Active, true);
        SessionState.SetBool(Passed, false);
        SessionState.SetInt(Phase, 0);
        SessionState.SetFloat(Deadline, (float)EditorApplication.timeSinceStartup + 150);
        EditorApplication.isPlaying = true;
    }

    private static void Poll()
    {
        if (!SessionState.GetBool(Active, false)) return;
        int phase = SessionState.GetInt(Phase, 0);
        if (phase == 12)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool(Active, false);
            Selection.objects = new UnityEngine.Object[0];
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.Exit(SessionState.GetBool(Passed, false) ? 0 : 1);
            return;
        }
        try
        {
            Require(EditorApplication.timeSinceStartup < SessionState.GetFloat(Deadline, 0), "Play test deadline");
            if (!EditorApplication.isPlaying || Time.time < 0.08f) return;
            if (phase == 0)
            {
                _plane = UnityEngine.Object.FindFirstObjectByType<PlaneController>();
                _hud = UnityEngine.Object.FindFirstObjectByType<PlaneHUD>();
                _sourcePropeller = _plane.Motor.transform.Find("ImportedPropeller");
                if (_sourcePropeller != null) _propellerStartRotation = _sourcePropeller.localRotation;
                _groundStart = _plane.Body.position;
                Check(_groundStart.y < 2 && _plane.Body.linearVelocity.magnitude < 0.3f && _plane.ActionMap.enabled
                    && _plane.Motor.Throttle == 0 && _plane.Motor.TargetThrottle == 0,
                    "Stationary runway start, zero throttle, enabled Plane action map");
                _background = InputSystem.settings.backgroundBehavior;
                _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
                _runInBackground = Application.runInBackground;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.runInBackground = true;
                _configured = true;
                // Only Unity's test devices are changed; no Windows mouse/keyboard input.
                foreach (InputDevice device in InputSystem.devices)
                    if (device is Keyboard && device.enabled) { Disabled.Add(device); InputSystem.DisableDevice(device); }
                _keyboard = InputSystem.AddDevice<Keyboard>();
                _keyboard.MakeCurrent();
                Takeoff.Add("time_s,x_m,height_m,z_m,speed_m_s,vertical_m_s,throttle,grounded");
                Press(); Next(100);
            }
            else if (phase == 100 && Elapsed(2f))
            {
                Check(_plane.IsGrounded && _plane.Body.linearVelocity.magnitude < 0.1f
                    && Vector3.Distance(_groundStart, _plane.Body.position) < 0.3f,
                    "Aircraft stays parked on physical wheel contacts without input");
                Check(!_plane.IsStalled && _hud.GForce > 0.7f && _hud.GForce < 1.3f,
                    "Parked aircraft reports ground support, approximately 1 G, and no stall warning");
                Press(Key.LeftShift); Next(101);
            }
            else if (phase == 101)
            {
                SampleTakeoff();
                Require(!Elapsed(18f), "Runway acceleration deadline");
                if (_plane.AirSpeed > 25f)
                {
                    Check(_plane.Body.position.z > _groundStart.z + 30 && Mathf.Abs(_plane.Body.position.x) < 10
                        && _plane.Motor.Throttle > 0.9f, "Shift accelerates along the runway using engine thrust");
                    Press(Key.LeftShift, Key.S); Next(102);
                }
            }
            else if (phase == 102 && Elapsed(0.2f))
            {
                Check(_plane.PitchInput > 0.9f, "Keyboard S commands rotation for takeoff");
                Press(Key.LeftShift); Next(103);
            }
            else if (phase == 103)
            {
                SampleTakeoff();
                Require(!Elapsed(12f), "Physical liftoff deadline");
                if (_plane.Body.position.y > 6 && !_plane.IsGrounded)
                {
                    Check(_plane.Body.linearVelocity.y > 1 && _plane.AirSpeed > 20
                        && _plane.Body.position.z < 390 && Mathf.Abs(_plane.Body.position.x) < 10,
                        "Native PhysX takeoff clears the runway without teleporting or setting velocity");
                    Check(_plane.WingLift.x > 0 && _plane.WingLift.y > 0 && !_plane.IsStalled,
                        "Lift from both wings supports takeoff without a false stall warning");
                    File.WriteAllLines("Verification/Assignment02/takeoff.csv", Takeoff);
                    PlaceAirborne(); Press(Key.W, Key.UpArrow, Key.A, Key.Q); Next(-1);
                }
            }
            else if (phase == -1 && Elapsed(0.15f))
            {
                Check(_plane.PitchInput < -0.9f && _plane.RollInput < -0.9f && _plane.YawInput < -0.9f,
                    "W/up, A and Q produce negative pitch, roll and yaw actions");
                PlaceAirborne(); Press(Key.DownArrow); Next(-2);
            }
            else if (phase == -2 && Elapsed(0.15f))
            {
                Check(_plane.PitchInput > 0.9f && Mathf.Abs(_plane.RollInput) < 0.01f && Mathf.Abs(_plane.YawInput) < 0.01f,
                    "Down arrow is an alternative positive pitch binding");
                PlaceAirborne(); Press(Key.S); Next(1);
            }
            else if (phase == 1 && Elapsed(0.25f))
            {
                Check(_plane.PitchInput > 0.9f && _plane.Body.angularVelocity.x < -0.04f, "S pulls up through horizontal tail forces");
                if (_sourcePropeller != null)
                    Check(Quaternion.Angle(_sourcePropeller.localRotation, _propellerStartRotation) > 1
                        && _sourcePropeller.GetComponentInChildren<MeshRenderer>().enabled,
                        "Downloaded propeller mesh is visible and rotates through Engine");
                PlaceAirborne(); Press(Key.D); Next(2);
            }
            else if (phase == 2 && Elapsed(0.25f))
            {
                Check(_plane.RollInput > 0.9f && _plane.Body.angularVelocity.z < -0.04f && _plane.WingLift.x > _plane.WingLift.y, "D rolls right via differential wing lift");
                PlaceAirborne(); Press(Key.E); Next(3);
            }
            else if (phase == 3 && Elapsed(0.25f))
            {
                Check(_plane.YawInput > 0.9f && _plane.Body.angularVelocity.y > 0.03f, "E yaws right through vertical tail forces");
                PlaceAirborne(); _throttle = _plane.Motor.Throttle; Press(Key.LeftShift); Next(4);
            }
            else if (phase == 4 && Elapsed(0.6f))
            {
                Check(_plane.Motor.Throttle > _throttle + 0.04f && _plane.Motor.Throttle < _plane.Motor.TargetThrottle, "Shift increases throttle with delayed engine response");
                _throttle = _plane.Motor.Throttle; Press(Key.LeftCtrl); Next(5);
            }
            else if (phase == 5 && Elapsed(0.8f))
            {
                Check(_plane.Motor.Throttle < _throttle - 0.04f, "Ctrl decreases throttle");
                PlaceAirborne(); Press(Key.Space); Next(6);
            }
            else if (phase == 6 && Elapsed(0.2f))
            {
                Check(_plane.Braking && _plane.AerodynamicDrag > 1000, "Space adds aerodynamic brake drag");
                Press(); Next(7);
            }
            else if (phase == 7 && Elapsed(0.2f))
            {
                Check(!_plane.Braking && Mathf.Abs(_plane.PitchInput) < 0.01f && Mathf.Abs(_plane.RollInput) < 0.01f && Mathf.Abs(_plane.YawInput) < 0.01f, "Released actions return to neutral");
                _plane.Body.position = new Vector3(60, 140, 60);
                Press(Key.R); Next(8);
            }
            else if (phase == 8 && Elapsed(0.12f))
            {
                Check(Vector3.Distance(_plane.Body.position, _groundStart) < 0.3f
                    && _plane.Motor.TargetThrottle == 0 && _plane.Body.linearVelocity.magnitude < 0.5f,
                    "R returns aircraft to its runway parking pose with zero throttle and speed");
                PlaceAirborne();
                Press(); Next(9);
            }
            else if (phase == 9 && Elapsed(1.2f))
            {
                Check(_hud.GForce > 0.5f && _hud.GForce < 2f && !float.IsNaN(_hud.VerticalSpeed) && !float.IsNaN(_hud.Attitude.x), "HUD samples finite telemetry and approximately 1 G supported flight");
                if (_plane.GetComponent<FlightForceDisplay>() != null)
                {
                    var visualizers = _plane.GetComponentsInChildren<LectureOne.ForceVisualizer>();
                    int entries = 0;
                    foreach (var visualizer in visualizers) entries += visualizer.Forces.Count;
                    Check(visualizers.Length == 6 && entries == 10
                        && _plane.GetComponent<LectureOne.ForceVisualizer>().Forces[0].Vector.y < -4000,
                        "Complete package force visualizers update live without accumulating entries");
                }
                Check(Vector3.Dot(Camera.main.transform.position - _plane.transform.position, _plane.transform.forward) < -5, "Follow camera stays behind the aircraft");
                _plane.Body.rotation = Quaternion.Euler(-24, 0, 0);
                _plane.Body.linearVelocity = Vector3.forward * 26;
                _plane.Body.angularVelocity = Vector3.zero;
                Next(10);
            }
            else if (phase == 10 && Elapsed(0.08f))
            {
                var wing = _plane.GetComponentInChildren<WingAerodynamics>();
                Check(_plane.IsStalled && wing.AngleOfAttack > 16 && wing.LiftCoefficient < 0.5f, "High AoA produces physical lift loss and stall indication");
                _plane.ResetFlight(); Next(11);
            }
            else if (phase == 11 && Elapsed(0.8f))
            {
                Check(_plane.IsGrounded && !_plane.IsStalled && _plane.Body.linearVelocity.magnitude < 0.1f
                    && _plane.Motor.TargetThrottle == 0, "Reset after stall restores stationary runway parking");
                Finish(true, "ASSIGNMENT02_PLAY_CHECKS_PASSED");
            }
        }
        catch (Exception exception) { Finish(false, "FAIL: " + exception); }
    }

    private static void Press(params Key[] keys) { InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys)); }
    private static void Next(int phase) { _phaseTime = Time.time; SessionState.SetInt(Phase, phase); }
    private static bool Elapsed(float time) => Time.time - _phaseTime >= time;
    // Controlled airborne fixtures isolate aerodynamic checks AFTER the unmodified ground-to-air test.
    private static void PlaceAirborne()
    {
        _plane.ResetFlight();
        _plane.Body.position = new Vector3(0, 1000, 0);
        _plane.Body.rotation = Quaternion.identity;
        _plane.Body.linearVelocity = Vector3.forward * 26;
        _plane.Body.angularVelocity = Vector3.zero;
        _plane.Motor.InitializeThrottle(0.4f);
    }
    private static void SampleTakeoff()
    {
        if (Time.time - _lastSample < 0.2f) return;
        _lastSample = Time.time;
        Vector3 p = _plane.Body.position;
        Takeoff.Add(string.Join(",", Array.ConvertAll(new[] { Time.time, p.x, p.y, p.z, _plane.AirSpeed,
            _plane.Body.linearVelocity.y, _plane.Motor.Throttle }, x => x.ToString("F4", CultureInfo.InvariantCulture)))
            + "," + _plane.IsGrounded);
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Check(bool condition, string message) { Require(condition, message); Results.Add("PASS: " + message); }

    private static void Finish(bool success, string message)
    {
        if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
        foreach (InputDevice device in Disabled) if (device.added) InputSystem.EnableDevice(device);
        Disabled.Clear();
        if (_configured)
        {
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
            Application.runInBackground = _runInBackground;
        }
        Results.Add(message);
        Directory.CreateDirectory("Verification/Assignment02");
        if (Takeoff.Count > 1) File.WriteAllLines("Verification/Assignment02/takeoff.csv", Takeoff);
        File.WriteAllLines("Verification/Assignment02/play-mode.txt", Results);
        Debug.Log(message);
        SessionState.SetBool(Passed, success);
        SessionState.SetInt(Phase, 12);
        EditorApplication.isPlaying = false;
    }
}
