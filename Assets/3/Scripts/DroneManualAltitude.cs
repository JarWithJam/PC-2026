using UnityEngine;
using UnityEngine.InputSystem;

// Полный исходный класс из пользовательского пакета; глобальный namespace сохранён.
[RequireComponent(typeof(Rigidbody))]
public class DroneManualAltitude : MonoBehaviour
{
    [SerializeField] private float _pitchAcceleration = 4f;
    [SerializeField] private float _rollAcceleration = 4f;
    [SerializeField] private float _yawAcceleretion = 4f;
    Rigidbody rigidbody;

    private void Awake() => rigidbody = GetComponent<Rigidbody>();
    private void FixedUpdate()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        float pitch = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
        float roll = (keyboard.aKey.isPressed ? 1f : 0f) - (keyboard.dKey.isPressed ? 1f : 0f);
        float yaw = (keyboard.qKey.isPressed ? 1f : 0f) - (keyboard.eKey.isPressed ? 1f : 0f);
        Vector3 angularAcceleration = new Vector3(pitch * _pitchAcceleration, yaw * _yawAcceleretion, roll * _rollAcceleration);
        rigidbody.AddRelativeTorque(angularAcceleration, ForceMode.Acceleration);
    }
}
