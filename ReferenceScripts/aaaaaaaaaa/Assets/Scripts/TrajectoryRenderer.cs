using UnityEngine;

[RequireComponent(typeof(LineRenderer))]

public class TrajectoryRenderer : MonoBehaviour
{
    [Header("Draw")]
    [SerializeField] private int _pointCount = 30;
    [SerializeField] private float _timeStep = 0.1f;
    [SerializeField] private float _width = 0.02f;

    private LineRenderer _lineRenderer;

    private void Awake()
    {
        _lineRenderer = GetComponent<LineRenderer>();
        _lineRenderer.useWorldSpace = true;
        _lineRenderer.startWidth = _width;
    }

    public void DrawVacuum(Vector3 startPosition, Vector3 startVelocity) 
    {
        if (_pointCount < 2) _pointCount = 2;
        _lineRenderer.positionCount = _pointCount;

        for (int i=0; i< _pointCount; i++)
        {
            float t = i * _timeStep;
            Vector3 position = startPosition + t * startVelocity + Physics.gravity * (0.5f * (t * t));
            _lineRenderer.SetPosition(i, position);
        }
    }
}
