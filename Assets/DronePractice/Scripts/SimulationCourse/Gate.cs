using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Ворота: триггер в проёме рамки. Засчитывается, только если техника летит/едет
    /// по направлению ворот (forward) и ворота идут в курсе по порядку.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Gate : MonoBehaviour
    {
        [SerializeField] private Renderer[] _frame;

        private GateCourse _course;
        private Rigidbody _candidate;
        private bool _fromBehind, _clear;
        private float _lastContact = float.NegativeInfinity;
        private MaterialPropertyBlock _colorBlock;

        public int Index { get; private set; }

        public void Bind(GateCourse course, int index)
        {
            _course = course;
            Index = index;
            GetComponent<BoxCollider>().isTrigger = true;
        }

        public void SetColor(Color color)
        {
            if (_colorBlock == null) _colorBlock = new MaterialPropertyBlock();
            _colorBlock.SetColor("_Color", color);
            foreach (Renderer part in _frame) part.SetPropertyBlock(_colorBlock);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_course == null || other.attachedRigidbody == null) return;
            if (!_course.IsVehicle(other.attachedRigidbody)) return;
            _candidate = other.attachedRigidbody;
            _fromBehind = transform.InverseTransformPoint(_candidate.worldCenterOfMass).z < 0f;
            _clear = Time.fixedTime - _lastContact > Time.fixedDeltaTime * 1.5f;
            CheckClearance(other);
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.attachedRigidbody == _candidate) CheckClearance(other);
        }

        private void OnTriggerExit(Collider other)
        {
            if (_candidate == null || other.attachedRigidbody != _candidate) return;
            // Count only after the whole collider has left the front of the opening.
            if (_fromBehind && other is BoxCollider box
                && LocalBounds(box).min.z >= GetComponent<BoxCollider>().size.z * 0.5f - 0.001f
                && Vector3.Dot(_candidate.linearVelocity, transform.forward) > 0f)
            {
                if (_clear) _course.OnGateEntered(this, _candidate);
                else _course.RejectPass(this);
            }
            _candidate = null;
        }

        public void MarkFrameContact(Rigidbody body)
        {
            if (_course == null || !_course.IsVehicle(body)) return;
            _lastContact = Time.fixedTime;
            if (_candidate == body) _clear = false;
        }

        public void ResetPass()
        {
            _candidate = null; _lastContact = float.NegativeInfinity;
            _fromBehind = false; _clear = false;
        }

        private void CheckClearance(Collider other)
        {
            if (!(other is BoxCollider box)) { _clear = false; return; }
            Bounds bounds = LocalBounds(box);
            Vector3 opening = GetComponent<BoxCollider>().size * 0.5f;
            if (bounds.min.z <= 0.135f && bounds.max.z >= -0.135f
                && (bounds.min.x <= -opening.x || bounds.max.x >= opening.x || bounds.min.y <= -opening.y || bounds.max.y >= opening.y))
                _clear = false;
        }

        private Bounds LocalBounds(BoxCollider box)
        {
            Vector3 half = box.size * 0.5f;
            Vector3 min = Vector3.one * float.PositiveInfinity, max = Vector3.one * float.NegativeInfinity;
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 corner = transform.InverseTransformPoint(box.transform.TransformPoint(
                            box.center + Vector3.Scale(half, new Vector3(x, y, z))));
                        min = Vector3.Min(min, corner); max = Vector3.Max(max, corner);
                    }
            var bounds = new Bounds(); bounds.SetMinMax(min, max); return bounds;
        }
    }
}
