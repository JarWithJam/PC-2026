using UnityEngine;
using UnityEngine.InputSystem;

public class DronePracticeSession : MonoBehaviour
{
    [SerializeField] private GimblLock _demonstration;
    [SerializeField] private GameObject _demonstrationRoot;
    [SerializeField] private Rigidbody _drone;
    [SerializeField] private DronePracticeCamera _camera;
    [SerializeField] private GameObject _flightMarkers;
    [SerializeField] private SimulationCourse.GateCourse _course;
    private Vector3 _spawnPosition;
    private Quaternion _spawnRotation;
    public bool FlightMode { get; private set; }
    public GimblLock Demonstration => _demonstration;
    public Rigidbody Drone => _drone;
    public SimulationCourse.DroneAutoLevel Stabilizer => _drone.GetComponent<SimulationCourse.DroneAutoLevel>();
    public SimulationCourse.GateCourse Course => _course;

    private void Awake()
    {
        _spawnPosition = _drone.position;
        _spawnRotation = _drone.rotation;
        SetFlightMode(true);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.tabKey.wasPressedThisFrame) SetFlightMode(!FlightMode);
        if (!FlightMode) return;
        if (keyboard.rKey.wasPressedThisFrame) ResetFlight();
        if (keyboard.tKey.wasPressedThisFrame) Stabilizer.enabled = !Stabilizer.enabled;
    }

    public void SetFlightMode(bool enabled)
    {
        FlightMode = enabled;
        _demonstrationRoot.SetActive(!enabled);
        _drone.gameObject.SetActive(enabled);
        _flightMarkers.SetActive(enabled);
        if (enabled) ResetFlight();
        _camera.SetFlightMode(enabled);
    }

    public void ResetFlight()
    {
        _drone.position = _spawnPosition;
        _drone.rotation = _spawnRotation;
        _drone.linearVelocity = Vector3.zero;
        _drone.angularVelocity = Vector3.zero;
        _course.ResetCourse();
        Stabilizer.enabled = true;
        _drone.WakeUp();
    }
}
