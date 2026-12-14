using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(TrajectoryRenderer))]

public class CannotController : MonoBehaviour
{
    [SerializeField] private Transform _muzzle;
    [SerializeField] private TrajectoryRenderer _trajectoryRenderer;
    [SerializeField] private GameObject _projectilePrefab;

    [SerializeField] private float _launchSpeed = 20f;

    [Header("Air Physics")]
    [SerializeField] private float _mass = 1f;
    [SerializeField] private float _radius = 0.1f;
    [SerializeField] private float _dragCoefficient = 0.47f;
    [SerializeField] private float _airDencity = 1.225f;
    [SerializeField] private Vector3 _wind = Vector3.zero;




    private void Awake()
    {
        if(_trajectoryRenderer == null)
            _trajectoryRenderer = GetComponent<TrajectoryRenderer>();
    }

    private void Update()
    {
        HandleFireInput();
        UpdateTrajectory();
    }

    private void UpdateTrajectory() 
    {
        if(_muzzle == null || _trajectoryRenderer == null) return;
        Vector3 initialVelocity = _muzzle.forward*_launchSpeed;
        _trajectoryRenderer.DrawVacuum(_muzzle.position, initialVelocity);
    }

    private void Fire()
    {
        if (_projectilePrefab == null || _muzzle == null) return;
        Vector3 initialVelocity = _muzzle.forward*_launchSpeed;
        GameObject core = Instantiate(_projectilePrefab, _muzzle.position, Quaternion.identity);

        QuadricDrag drag = core.GetComponent<QuadricDrag>();
        drag.SetPhysicalParams(m:_mass, r:_radius, cd:_dragCoefficient, rho: _airDencity, _wind, initialVelocity);
    }

    private void HandleFireInput()
    {
        Keyboard keyboard = Keyboard.current;
        if(keyboard == null) return;
        if (keyboard.backspaceKey.wasPressedThisFrame)
        {
            Fire();
        }
    }
}
