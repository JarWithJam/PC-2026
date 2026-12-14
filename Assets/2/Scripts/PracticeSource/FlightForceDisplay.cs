using LectureOne;
using UnityEngine;

// Connects the package's complete Force/ForceVisualizer classes to existing telemetry.
// This component only records vectors for Gizmos; it never applies physical forces.
[DefaultExecutionOrder(1000)]
[RequireComponent(typeof(PlaneController), typeof(ForceVisualizer))]
public class FlightForceDisplay : MonoBehaviour
{
    private WingAerodynamics[] _wings;
    private TailAerodynamics[] _tails;
    private Engine _engine;
    private Rigidbody _body;

    private void Awake() { CacheModules(); }
    private void FixedUpdate() { RefreshForces(); }

    private void CacheModules()
    {
        _wings = GetComponentsInChildren<WingAerodynamics>();
        _tails = GetComponentsInChildren<TailAerodynamics>();
        _engine = GetComponentInChildren<Engine>();
        _body = GetComponent<Rigidbody>();
    }

    public void RefreshForces()
    {
        if (_body == null) CacheModules();
        ForceVisualizer gravity = GetComponent<ForceVisualizer>();
        gravity.Forces.Clear();
        gravity.AddForce(_body.mass * Physics.gravity, Color.white, "Weight (N)");
        foreach (WingAerodynamics wing in _wings)
            Display(wing.GetComponent<ForceVisualizer>(), wing.LiftForce, wing.DragForce);
        foreach (TailAerodynamics tail in _tails)
            Display(tail.GetComponent<ForceVisualizer>(), tail.LiftForce, tail.DragForce);
        ForceVisualizer engine = _engine.GetComponent<ForceVisualizer>();
        engine.Forces.Clear();
        engine.AddForce(_engine.transform.forward * _engine.Thrust, new Color(1, 0.5f, 0.1f), "Thrust (N)");
    }

    private static void Display(ForceVisualizer visualizer, Vector3 lift, Vector3 drag)
    {
        visualizer.Forces.Clear();
        visualizer.AddForce(lift, Color.green, "Lift (N)");
        visualizer.AddForce(drag, Color.cyan, "Drag (N)");
    }
}
