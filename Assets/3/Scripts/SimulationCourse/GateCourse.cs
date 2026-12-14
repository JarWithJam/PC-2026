using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Трасса из ворот: порядок прохождения, счётчик и время от первых до последних ворот.</summary>
    public sealed class GateCourse : MonoBehaviour
    {
        private static readonly Color PendingColor = new Color(0.9f, 0.9f, 0.9f);
        private static readonly Color NextColor = new Color(1f, 0.8f, 0.1f);
        private static readonly Color PassedColor = new Color(0.2f, 0.8f, 0.3f);

        [SerializeField] private Rigidbody _vehicle;
        [SerializeField] private Gate[] _gates;

        private bool _running;

        public int Passed { get; private set; }
        public int Total => _gates.Length;
        public bool Finished => Passed >= _gates.Length;
        public float Elapsed { get; private set; }
        public string Message { get; private set; } = "Пролетите жёлтую рамку по направлению красного носа";
        public int RejectedPasses { get; private set; }
        public Gate[] Gates => _gates;

        private void Awake()
        {
            ResetCourse();
        }

        private void Update()
        {
            if (_running && !Finished) Elapsed += Time.deltaTime;
        }

        public void OnGateEntered(Gate gate, Rigidbody body)
        {
            if (body != _vehicle || Finished || gate.Index != Passed) return;
            if (Vector3.Dot(body.linearVelocity, gate.transform.forward) <= 0f) return;

            _running = true;
            Passed++;
            Message = Finished ? "Трасса пройдена чисто! R — повторить" : "Чистый пролёт! Следующая рамка: " + (Passed + 1);
            RefreshColors();
        }

        public bool IsVehicle(Rigidbody body) => body == _vehicle;

        public void RejectPass(Gate gate)
        {
            if (gate.Index != Passed || Finished) return;
            RejectedPasses++;
            Message = "Касание рамки " + (gate.Index + 1) + ": вернитесь перед ней и повторите пролёт";
        }

        public void ResetCourse()
        {
            Passed = 0; Elapsed = 0; RejectedPasses = 0; _running = false;
            Message = "Пролетите жёлтую рамку по направлению красного носа";
            for (int i = 0; i < _gates.Length; i++)
            {
                _gates[i].Bind(this, i);
                _gates[i].ResetPass();
            }
            RefreshColors();
        }

        private void RefreshColors()
        {
            for (int i = 0; i < _gates.Length; i++)
            {
                _gates[i].SetColor(i < Passed ? PassedColor : i == Passed ? NextColor : PendingColor);
            }
        }
    }
}
