using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
// Полный QuadricDrag из aaaaaaaaaa.unitypackage выполняет сам расчёт сопротивления.
// Этот компонент сохраняет существующие ссылки префаба и настройки сферического ядра.
public class QuadraticDrag : QuadricDrag
{
    public float Mass => _mass;
    public float Radius => _radius;

    protected override void Awake() { base.Awake(); }

    public override void SetPhysicalParams(float m, float r, float Cd, float rho, Vector3 w, Vector3 initialVelocity)
    {
        base.SetPhysicalParams(m, r, Cd, rho, w, initialVelocity);
        _rigidbody.angularDamping = 0f;
        _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;

        // У встроенной Sphere радиус меша 0.5: диаметр масштаба равен 2r.
        transform.localScale = Vector3.one * (2f * _radius);
        GetComponent<SphereCollider>().radius = 0.5f;
    }

}
