using UnityEngine;

public class DroneRotorVisuals : MonoBehaviour
{
    [SerializeField] private Transform[] _rotors;
    [SerializeField] private DroneLift _lift;
    [SerializeField] private bool _powered;
    private void Update()
    {
        float speed = _lift == null ? (_powered ? 1400f : 220f) : 650f + _lift.ThrustAcceleration * 80f;
        for (int i = 0; i < _rotors.Length; i++)
            _rotors[i].Rotate(Vector3.up, speed * Time.deltaTime * ((i & 1) == 0 ? 1 : -1), Space.Self);
    }
}
