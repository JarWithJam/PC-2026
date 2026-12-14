using System.ComponentModel.Design;
using UnityEngine;
using UnityEngine.InputSystem;


[RequireComponent (typeof(Rigidbody))]
public class DroneLift : MonoBehaviour
{
    [SerializeField, Min(0f)] private float _climbAcceleration = 7f;
    [SerializeField] private bool compensateTilt = true;
    [SerializeField, Range(0.3f, 1f)] private float minCosTilt = 0.5f;
    [SerializeField, Min(0f)] private float maxThrust = 25f;
    private Rigidbody _rigidbody;


    public float ThrustAcceleration { get; private set; }
    public float HoverAcceleration => -Physics.gravity.y;

    private void Awake() => _rigidbody = GetComponent<Rigidbody>();

    private void FixedUpdate()
    {
        Keyboard keyboard = Keyboard.current;
        float climb = 0;

        if (keyboard != null) 
        {
            if(keyboard.spaceKey.isPressed) climb+=1f;
            if (keyboard.leftCtrlKey.isPressed) climb -= 1f;
        }

        float vertical = HoverAcceleration + climb * 1f;

        if (compensateTilt) 
        {
            float cosTilt = Vector3.Dot(lhs: transform.up, rhs: Vector3.up);
            vertical /= Mathf.Max(cosTilt, minCosTilt);
        }

        ThrustAcceleration = Mathf.Clamp(vertical, min:0f, maxThrust);

        //float acceleration = Mathf.Max(0f, -Physics.gravity.y + climb * _climbAcceleration);
        _rigidbody.AddRelativeForce(Vector3.up * ThrustAcceleration, ForceMode.Acceleration);
    }
}
