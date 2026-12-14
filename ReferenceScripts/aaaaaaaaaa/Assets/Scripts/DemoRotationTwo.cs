using UnityEngine;
using UnityEngine.InputSystem;

public class DemoRotationTwo : MonoBehaviour
{
    [SerializeField] private Transform _eulerArrow;
    [SerializeField] private Transform _rotateArrow;
    [SerializeField, Min(1f)] private float _degreesPerSecond = 45;

    // Update is called once per frame
    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.wKey.isPressed) return;

        float step = _degreesPerSecond * Time.deltaTime;
        //nonono
        Vector3 euler = _eulerArrow.eulerAngles;
        euler.x += step;
        _eulerArrow.eulerAngles = euler;
        //sehr gut
        _rotateArrow.Rotate(Vector3.right, step, relativeTo:Space.Self);
    }
}
