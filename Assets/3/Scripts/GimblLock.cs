using UnityEngine;
using UnityEngine.InputSystem;

// Собрано из фрагментов двух практик Buildin. Имя класса сохранено из материала.
public class GimblLock : MonoBehaviour
{
    public enum RightMode { EulerMode, QuaternionMode }

    [Header("Эйлер углы")]
    [Range(-180, 180), SerializeField] private float _yawDeg;
    [Range(-180, 180), SerializeField] private float _pitchDeg;
    [Range(-180, 180), SerializeField] private float _rollDeg;
    [SerializeField] private RightMode _rightMode = RightMode.QuaternionMode;
    [SerializeField] private Transform _leftRoot, _rightRoot;
    [SerializeField] private Transform _yawTransform, _pitchTransform, _rollTransform, _leftArrow;
    [SerializeField, Min(1)] private float _degreesPerSecond = 55f;

    private Quaternion _qRight = Quaternion.identity;
    private float _yawPrev, _pitchPrev, _rollPrev;

    public Vector3 Angles => new Vector3(_yawDeg, _pitchDeg, _rollDeg);
    public RightMode Mode => _rightMode;
    public Transform LeftArrow => _leftArrow;
    public Transform RightRoot => _rightRoot;
    public Transform YawTransform => _yawTransform;
    public Transform PitchTransform => _pitchTransform;
    public Transform RollTransform => _rollTransform;
    public Quaternion Orientation => _qRight;
    // Ось yaw — Y внешней системы, ось roll — Z системы после pitch.
    public float AxisAlignment => Mathf.Abs(Vector3.Dot(_leftRoot.up, _rollTransform.forward));
    public bool IsGimbalLocked => AxisAlignment > 0.999f;

    private void Awake() { ResetBoth(); }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.rKey.wasPressedThisFrame) ResetBoth();
            if (keyboard.digit1Key.wasPressedThisFrame) ShowLock();
            if (keyboard.digit2Key.wasPressedThisFrame) SetMode(
                _rightMode == RightMode.QuaternionMode ? RightMode.EulerMode : RightMode.QuaternionMode);
            float step = _degreesPerSecond * Time.deltaTime;
            _yawDeg += ((keyboard.eKey.isPressed ? 1 : 0) - (keyboard.qKey.isPressed ? 1 : 0)) * step;
            _pitchDeg += ((keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0)) * step;
            _rollDeg += ((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0)) * step;
        }
        ApplyRotations();
    }

    public void SetAngles(float yaw, float pitch, float roll)
    {
        _yawDeg = yaw; _pitchDeg = pitch; _rollDeg = roll;
        ApplyRotations();
    }

    public void ApplyRotations()
    {
        // Учебная иерархия yaw -> pitch -> roll, без чтения Transform.eulerAngles.
        _yawTransform.localRotation = Quaternion.Euler(0f, _yawDeg, 0f);
        _pitchTransform.localRotation = Quaternion.Euler(_pitchDeg, 0f, 0f);
        _rollTransform.localRotation = Quaternion.Euler(0f, 0f, _rollDeg);

        if (_rightMode == RightMode.QuaternionMode)
        {
            float dYaw = _yawDeg - _yawPrev;
            float dPitch = _pitchDeg - _pitchPrev;
            float dRoll = _rollDeg - _rollPrev;
            Quaternion dQ =
                Quaternion.AngleAxis(dRoll, _rightRoot.forward) *
                Quaternion.AngleAxis(dPitch, _rightRoot.right) *
                Quaternion.AngleAxis(dYaw, _rightRoot.up);
            // forward/right/up заданы в МИРОВЫХ координатах: приращение умножается слева.
            _qRight = Normalized(dQ * _qRight);
            _rightRoot.rotation = _qRight;
        }
        else
        {
            _rightRoot.rotation = _leftArrow.rotation;
            _qRight = _rightRoot.rotation;
        }
        _yawPrev = _yawDeg; _pitchPrev = _pitchDeg; _rollPrev = _rollDeg;
        // Не ограничиваем pitch на 90 градусах; переносим полные обороты без скачка приращения.
        _yawDeg = Wrap(_yawDeg); _yawPrev = _yawDeg;
        _pitchDeg = Wrap(_pitchDeg); _pitchPrev = _pitchDeg;
        _rollDeg = Wrap(_rollDeg); _rollPrev = _rollDeg;
    }

    public void ResetBoth()
    {
        _yawDeg = _pitchDeg = _rollDeg = 0;
        _yawPrev = _pitchPrev = _rollPrev = 0;
        _qRight = Quaternion.identity;
        _rightRoot.rotation = _qRight;
        ApplyRotations();
    }

    public void ShowLock()
    {
        ResetBoth();
        SetAngles(0, 90, 0);
    }

    public void SetMode(RightMode mode)
    {
        _rightMode = mode;
        _qRight = _rightRoot.rotation;
        _yawPrev = _yawDeg; _pitchPrev = _pitchDeg; _rollPrev = _rollDeg;
        ApplyRotations();
    }

    private static float Wrap(float angle) => Mathf.Repeat(angle + 180f, 360f) - 180f;

    public static Quaternion Normalized(Quaternion q)
    {
        float m = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
        if (m < 1e-6f) return Quaternion.identity;
        return new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m);
    }
}
