using UnityEngine;

public class DronePracticeCamera : MonoBehaviour
{
    [SerializeField] private Transform _target;
    [SerializeField] private Vector3 _flightOffset = new Vector3(0, 2, -4.5f);
    private Vector3 _demoPosition;
    private Quaternion _demoRotation;
    private bool _flight;

    private void Awake()
    {
        // The scene opens on the gate course, while Tab can still show the old demonstration.
        _demoPosition = new Vector3(0, 7, -13.2f);
        _demoRotation = Quaternion.LookRotation(new Vector3(0, 2.7f, 0) - _demoPosition);
    }
    public void SetFlightMode(bool flight)
    {
        // Session.Awake может выполниться раньше Camera.Awake.
        if (_demoRotation == default(Quaternion)) Awake();
        _flight = flight;
        if (!flight) transform.SetPositionAndRotation(_demoPosition, _demoRotation);
        else Follow(1f);
    }
    private void LateUpdate() { if (_flight) Follow(1f - Mathf.Exp(-6f * Time.deltaTime)); }
    private void Follow(float blend)
    {
        Quaternion heading = Quaternion.Euler(0, _target.eulerAngles.y, 0);
        Vector3 desired = _target.position + heading * _flightOffset;
        transform.position = Vector3.Lerp(transform.position, desired, blend);
        Quaternion look = Quaternion.LookRotation(_target.position + heading * Vector3.forward * 2f + Vector3.up * 0.35f - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, blend);
    }
}
