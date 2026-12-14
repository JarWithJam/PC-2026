using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class QuadricDrag : MonoBehaviour
{
    private float _area;
    //[SerializeField] private Rigidbody _rigidbody;

    protected float _mass = 1f;
    protected float _radius = 0.1f;
    private float _dragCoefficient = 0.48f;
    private float _airDencity = 1.225f;
    private Vector3 _wind = Vector3.zero;
    protected Rigidbody _rigidbody;

    protected virtual void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _area = Mathf.PI * _radius * _radius;

    }

    protected virtual void FixedUpdate()
    {
        Vector3 vRel = _rigidbody.linearVelocity - _wind;
        float speed = vRel.magnitude;

        if (speed < 1e-6f) return;
        Vector3 drag = -0.5f * _airDencity * _dragCoefficient * _area * speed * vRel;
        _rigidbody.AddForce(drag, ForceMode.Force);

    }

    public virtual void SetPhysicalParams(float m, float r, float cd, float rho, Vector3 wind, Vector3 initialVelocity)
    {
        if (_rigidbody == null) _rigidbody = GetComponent<Rigidbody>();
        _mass = Mathf.Max(0.001f, m);
        _radius = Mathf.Max(0.001f, r);
        _dragCoefficient = Mathf.Max(0f, cd);
        _airDencity = Mathf.Max(0f, rho);
        _wind = wind;

        _rigidbody.mass = _mass;
        _rigidbody.linearDamping = 0;
        _rigidbody.useGravity = true;
        _rigidbody.linearVelocity = initialVelocity;
        _area = Mathf.PI*_radius * _radius;
    }
}
