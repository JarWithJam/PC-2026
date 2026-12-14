
using UnityEngine;
using UnityEngine.InputSystem;
//using UnityEngine.Quaternion;


public class DemoRotate : MonoBehaviour
{
    [SerializeField] private Transform _pitchThenYaw;
    [SerializeField] private Transform _yawThenPitch;
    [SerializeField, Range(0f, 180f)] private float _angle = 90f;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.digit1Key.wasPressedThisFrame) Apply();
        if (keyboard.digit0Key.wasPressedThisFrame) ResetBoth();
        if (keyboard.digit3Key.wasPressedThisFrame) CheckUnityEulerOrder();
    }

    void Apply() 
    {
        Quaternion pitch = Quaternion.AngleAxis(_angle, Vector3.right);
        Quaternion yaw = Quaternion.AngleAxis(_angle, Vector3.up);
        _pitchThenYaw.rotation = pitch * yaw;
        _yawThenPitch.rotation = yaw* pitch;

        Debug.Log($"PitchYaw: forward {_pitchThenYaw.forward}");
        Debug.Log($"YawPitch: forward {_yawThenPitch.forward}");

    }

    private void ResetBoth()
    {
        _pitchThenYaw.rotation = Quaternion.identity;
        _yawThenPitch.rotation= Quaternion.identity;
    }

    private void CheckUnityEulerOrder() 
    {
        Vector3 euler = new Vector3(30f, 4f, 60f);
        Quaternion fromUnity = Quaternion.Euler(euler);
        Quaternion manual = Quaternion.AngleAxis(euler.y, Vector3.up) 
            * Quaternion.AngleAxis(euler.x, Vector3.right)
            * Quaternion.AngleAxis(euler.z, Vector3.forward);

        float difference = Quaternion.Angle(fromUnity, manual);
        Debug.Log($"{difference}");

    }
}
