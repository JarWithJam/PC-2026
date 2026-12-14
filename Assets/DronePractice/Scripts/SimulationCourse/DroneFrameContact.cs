using UnityEngine;

namespace SimulationCourse
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DroneFrameContact : MonoBehaviour
    {
        [SerializeField] private GateCourse _course;
        private Rigidbody _body;

        private void Awake() { _body = GetComponent<Rigidbody>(); }
        private void OnCollisionEnter(Collision collision) { Register(collision); }
        private void OnCollisionStay(Collision collision) { Register(collision); }

        private void Register(Collision collision)
        {
            Gate gate = collision.collider.GetComponentInParent<Gate>();
            if (gate != null && _course.IsVehicle(_body)) gate.MarkFrameContact(_body);
        }
    }
}
