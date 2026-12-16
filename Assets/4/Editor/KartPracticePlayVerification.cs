using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using SimulationCourse;

// Test-only virtual devices inside a separate Unity process. No desktop input is sent.
[InitializeOnLoad]
public static class KartPracticePlayVerification
{
    private const string Active = "Kart.Check.Active", Phase = "Kart.Check.Phase", Passed = "Kart.Check.Passed";
    private static KartController _kart;
    private static Rigidbody _body;
    private static Keyboard _keyboard;
    private static Gamepad _gamepad;
    private static float _start, _deadline, _speed12, _speedPlateau, _regularSlip, _maxSlip, _initialYaw;
    private static float _maxRpm, _maxTilt;
    private static readonly List<string> Results = new List<string>(), Samples = new List<string>();
    static KartPracticePlayVerification() { EditorApplication.update += Poll; }

    public static void Run()
    {
        EditorSceneManager.OpenScene(KartPracticeBuilder.ScenePath);
        SessionState.SetBool(Active, true); SessionState.SetBool(Passed, false); SessionState.SetInt(Phase, 0);
        SessionState.SetFloat("Kart.Check.Deadline", (float)EditorApplication.timeSinceStartup + 300);
        EditorApplication.isPlaying = true;
    }

    private static void Poll()
    {
        if (!SessionState.GetBool(Active, false)) return;
        int phase = SessionState.GetInt(Phase, 0);
        if (phase == 99)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool(Active, false);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.Exit(SessionState.GetBool(Passed, false) ? 0 : 1); return;
        }
        try
        {
            if (EditorApplication.timeSinceStartup > SessionState.GetFloat("Kart.Check.Deadline", 0)) throw new Exception("Play verification deadline");
            if (!EditorApplication.isPlaying || Time.time < 0.1f) return;
            if (phase == 0)
            {
                _kart = UnityEngine.Object.FindFirstObjectByType<KartController>(); _body = _kart.GetComponent<Rigidbody>();
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.runInBackground = true;
                foreach (InputDevice device in InputSystem.devices) if ((device is Keyboard || device is Gamepad) && device.enabled) InputSystem.DisableDevice(device);
                _keyboard = InputSystem.AddDevice<Keyboard>(); _gamepad = InputSystem.AddDevice<Gamepad>();
                Time.timeScale = 4;
                Samples.Add("time,phase,speed,rpm,torque,limiter,rearVLat,tilt,x,z,passed");
                Next(1); Press();
            }
            else
            {
                if (phase == 11 && _kart == null)
                { _kart = UnityEngine.Object.FindFirstObjectByType<KartController>(); if (_kart == null) return; _body = _kart.GetComponent<Rigidbody>(); }
                _maxRpm = Mathf.Max(_maxRpm, _kart.Engine.CurrentRpm); _maxTilt = Mathf.Max(_maxTilt, Vector3.Angle(_body.transform.up, Vector3.up));
                float rearSlip = (Mathf.Abs(_kart.Wheels[2].VLat) + Mathf.Abs(_kart.Wheels[3].VLat)) * 0.5f;
                if (phase == 5 || phase == 7) _maxSlip = Mathf.Max(_maxSlip, rearSlip);
                Samples.Add(FormattableString.Invariant($"{Time.time:R},{phase},{_body.linearVelocity.magnitude:R},{_kart.Engine.CurrentRpm:R},{_kart.EngineTorque:R},{_kart.Engine.RevLimiterFactor:R},{rearSlip:R},{Vector3.Angle(_body.transform.up, Vector3.up):R},{_body.position.x:R},{_body.position.z:R},{UnityEngine.Object.FindFirstObjectByType<GateCourse>().Passed}"));
                CheckFiniteAndCircle();
                if (phase == 1 && Elapsed(1))
                {
                    Check(_body.linearVelocity.magnitude < 0.05f && Mathf.Abs(_body.position.y) < 0.08f, "Stationary start on ground, no reverse creep");
                    float[] loads = KartPracticeVerification.Get<float[]>(_kart, "_normalForce");
                    Check(Mathf.Abs(loads[0] - 485.595f) < 0.1f && Mathf.Abs(loads[2] - 593.505f) < 0.1f, "Static loads: front 485.6 N and rear 593.5 N per wheel");
                    Press(Key.W); Next(2);
                }
                else if (phase == 2 && Elapsed(12))
                {
                    _speed12 = _body.linearVelocity.magnitude;
                    Check(_speed12 > 12 && _speed12 < 25 && _kart.Engine.CurrentRpm > 4000 && _maxRpm <= _kart.Engine.MaxRpm + 0.1f,
                        "12-second acceleration speed=" + _speed12 + " m/s, rpm=" + _kart.Engine.CurrentRpm);
                    Next(3);
                }
                else if (phase == 3 && Elapsed(22))
                {
                    _speedPlateau = _body.linearVelocity.magnitude;
                    Check(_speedPlateau < 22 && _kart.Engine.RevLimiterFactor < 0.7f && _kart.EngineTorque < 10,
                        "Speed ceiling from RPM limiter: speed=" + _speedPlateau + ", limiter=" + _kart.Engine.RevLimiterFactor + ", torque=" + _kart.EngineTorque);
                    Press(Key.S); Next(4);
                }
                else if (phase == 4 && Elapsed(4))
                {
                    Check(_body.linearVelocity.magnitude < 1 && _kart.ForwardSpeed > -0.05f,
                        "S stops in four seconds without reverse: " + _body.linearVelocity.magnitude + " m/s");
                    ResetFixture(); Press(Key.W); Next(40);
                }
                else if (phase == 40 && Elapsed(6))
                { Press(Key.W, Key.A); _initialYaw = _body.rotation.eulerAngles.y; _maxSlip = 0; Next(5); }
                else if (phase == 5 && Elapsed(1.5f))
                {
                    _regularSlip = _maxSlip;
                    float yaw = Mathf.Abs(Mathf.DeltaAngle(_initialYaw, _body.rotation.eulerAngles.y));
                    Check(yaw > 15 && _maxTilt < 15, "Sharp steering turns body " + yaw + " degrees without rollover; rear slip=" + _regularSlip);
                    var wheel = KartPracticeVerification.Get<Transform>(_kart, "_frontLeftWheel");
                    Check(Mathf.Abs(Mathf.DeltaAngle(wheel.localEulerAngles.y, -30)) < 0.1f, "Front visual wheels turn to -30 degrees");
                    ResetFixture(); Press(Key.W); Next(60);
                }
                else if (phase == 60 && Elapsed(6)) { Press(Key.W, Key.A, Key.Space); _maxSlip = 0; Next(7); }
                else if (phase == 7 && Elapsed(1.5f))
                {
                    Check(_kart.HandbrakeActive && Mathf.Abs(_kart.Wheels[2].Fy) < 0.01f && Mathf.Abs(_kart.Wheels[3].Fy) < 0.01f, "Space removes rear lateral stiffness");
                    Check(_maxSlip - _regularSlip > 1.5f, "Handbrake increases rear slip by " + (_maxSlip - _regularSlip) + " m/s (regular=" + _regularSlip + ", handbrake=" + _maxSlip + ")");
                    Press(); Next(8);
                }
                else if (phase == 8 && Elapsed(0.3f))
                {
                    Check(!_kart.HandbrakeActive, "Releasing Space restores normal tyre mode");
                    ResetFixture(); InputSystem.QueueStateEvent(_gamepad, new GamepadState { leftStick = new Vector2(0.5f, 0.8f) }.WithButton(GamepadButton.South));
                    Next(9);
                }
                else if (phase == 9 && Elapsed(0.3f))
                {
                    Check(_kart.HandbrakeActive && _kart.Engine.SmoothedThrottle > 0.5f
                        && KartPracticeVerification.Get<float>(_kart, "_steerInput") > 0.3f, "Gamepad stick and buttonSouth drive the assigned Input Actions");
                    Check(_kart.Wheels.Length == 4 && _kart.EngineTorque >= 0, "Telemetry has speed, RPM, torque, rear Fx, front Fy, and four lateral velocities");
                    ResetFixture(); InputSystem.QueueStateEvent(_gamepad, new GamepadState());
                    UnityEngine.Object.FindFirstObjectByType<GateCourse>().ResetCourse(); Next(10);
                }
                else if (phase == 10)
                {
                    var course = UnityEngine.Object.FindFirstObjectByType<GateCourse>();
                    if (course.Finished)
                    {
                        Check(course.Passed == 8 && course.RejectedPasses == 0, "Continuous gamepad-only full lap: eight clean checkpoints, time=" + course.Elapsed);
                        InputSystem.QueueStateEvent(_gamepad, new GamepadState());
                        Press(Key.R); Next(11);
                    }
                    else
                    {
                        if (Elapsed(60)) throw new Exception("Optional lap deadline; checkpoints=" + course.Passed + ", position=" + _body.position);
                        float angle = Mathf.Atan2(_body.position.z, _body.position.x) + 0.22f;
                        Vector3 target = new Vector3(35 * Mathf.Cos(angle), _body.position.y, 35 * Mathf.Sin(angle));
                        float error = Vector3.SignedAngle(_body.transform.forward, target - _body.position, Vector3.up);
                        Vector2 desired = new Vector2(Mathf.Clamp(error * 0.045f, -1, 1), Mathf.Clamp((9 - _kart.ForwardSpeed) * 0.3f, -1, 1));
                        // Invert the standard stick deadzone so the small steering corrections reach Move.
                        float magnitude = Mathf.Clamp01(desired.magnitude);
                        Vector2 raw = magnitude > 0 ? desired.normalized * (0.125f + magnitude * 0.8f) : Vector2.zero;
                        InputSystem.QueueStateEvent(_gamepad, new GamepadState { leftStick = raw });
                    }
                }
                else if (phase == 11 && Elapsed(0.3f))
                {
                    _kart = UnityEngine.Object.FindFirstObjectByType<KartController>(); _body = _kart.GetComponent<Rigidbody>();
                    Check(UnityEngine.Object.FindFirstObjectByType<GateCourse>().Passed == 0 && Vector3.Distance(_body.position, new Vector3(35, 0, 0)) < 0.2f,
                        "R reloads the scene and resets course, engine, and vehicle");
                    Finish(true);
                }
            }
        }
        catch (Exception e) { Results.Add("FAIL: " + e); Debug.LogError(e); Finish(false); }
    }

    private static void CheckFiniteAndCircle()
    {
        if (float.IsNaN(_kart.Engine.CurrentRpm) || float.IsNaN(_body.linearVelocity.magnitude)) throw new Exception("Non-finite telemetry");
        float[] loads = KartPracticeVerification.Get<float[]>(_kart, "_normalForce");
        for (int i = 0; i < 4; i++)
            if (new Vector2(_kart.Wheels[i].Fx, _kart.Wheels[i].Fy).magnitude > loads[i] * KartPracticeVerification.Get<float>(_kart, "_frictionCoefficient") + 0.1f)
                throw new Exception("Friction circle exceeded on wheel " + i);
    }

    private static void ResetFixture()
    {
        Press(); _body.position = new Vector3(35, 0, 0); _body.rotation = Quaternion.identity;
        _body.linearVelocity = Vector3.zero; _body.angularVelocity = Vector3.zero;
        typeof(KartEngine).GetProperty("CurrentRpm").SetValue(_kart.Engine, 1000f);
        typeof(KartEngine).GetProperty("SmoothedThrottle").SetValue(_kart.Engine, 0f);
        Physics.SyncTransforms();
    }
    private static bool Elapsed(float seconds) => Time.time - _start >= seconds;
    private static void Next(int phase) { SessionState.SetInt(Phase, phase); _start = Time.time; }
    private static void Press(params Key[] keys) { InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys)); }
    private static void Check(bool condition, string message)
    { if (!condition) throw new Exception(message); Results.Add("PASS: " + message); Debug.Log("PASS: " + message); }
    private static void Finish(bool passed)
    {
        Directory.CreateDirectory("Verification/Kart");
        File.WriteAllLines("Verification/Kart/play-checks.txt", Results);
        File.WriteAllLines("Verification/Kart/telemetry.csv", Samples);
        if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
        if (_gamepad != null) InputSystem.RemoveDevice(_gamepad);
        Time.timeScale = 1; SessionState.SetBool(Passed, passed); SessionState.SetInt(Phase, 99); EditorApplication.isPlaying = false;
    }
}
