using UnityEngine;

public class DronePracticeHUD : MonoBehaviour
{
    [SerializeField] private DronePracticeSession _session;
    private GUIStyle _title, _label, _small, _center;
    public string[] Telemetry
    {
        get
        {
            if (_session.FlightMode)
            {
                Rigidbody body = _session.Drone;
                return new[] {
                    $"Высота  {body.position.y:F1} м",
                    $"Скорость  {body.linearVelocity.magnitude:F1} м/с",
                    $"Вертикальная скорость  {body.linearVelocity.y:+0.0;-0.0;0.0} м/с",
                    $"Наклон  {Vector3.Angle(body.transform.up, Vector3.up):F1}°",
                    $"Стабилизатор  {(_session.Stabilizer.enabled ? "включён" : "выключен")}" };
            }
            GimblLock demo = _session.Demonstration;
            Quaternion q = demo.Orientation;
            float norm = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return new[] {
                $"Совпадение осей yaw и roll  {demo.AxisAlignment:F3}",
                $"Норма кватерниона  {norm:F6}",
                $"q  ({q.x:F3}; {q.y:F3}; {q.z:F3}; {q.w:F3})" };
        }
    }

    private void OnGUI()
    {
        EnsureStyles();
        Matrix4x4 previous = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 1366f, Screen.height / 900f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float width = Screen.width / scale, height = Screen.height / scale;
        Panel(new Rect(18, 18, width - 36, 98));
        GUI.Label(new Rect(36, 28, 920, 38), _session.FlightMode ? "ЗАДАНИЕ №2  /  ДРОН СКВОЗЬ РАМКИ" : "ДРОН  /  УГЛЫ ЭЙЛЕРА И КВАТЕРНИОНЫ", _title);
        GUI.Label(new Rect(36, 76, 1000, 28), _session.FlightMode ? "Пять рамок разной высоты • Только по порядку • Без касаний перекладин" : "Сравнение вложенных осей и локальных приращений кватерниона", _label);
        if (GUI.Button(new Rect(width - 235, 43, 195, 44), _session.FlightMode ? "Tab  К демонстрации" : "Tab  Полёт дрона"))
            _session.SetFlightMode(!_session.FlightMode);
        if (_session.FlightMode) DrawFlight(width, height);
        else DrawDemonstration(width, height);
        GUI.matrix = previous;
    }

    private void DrawDemonstration(float width, float height)
    {
        GimblLock demo = _session.Demonstration;
        _center.normal.textColor = new Color(0.4f, 0.88f, 1f);
        GUI.Label(new Rect(35, 132, width / 2 - 50, 34), "ЭЙЛЕР  /  YAW → PITCH → ROLL", _center);
        _center.normal.textColor = new Color(1f, 0.79f, 0.32f);
        GUI.Label(new Rect(width / 2 + 15, 132, width / 2 - 50, 34),
            demo.Mode == GimblLock.RightMode.QuaternionMode ? "КВАТЕРНИОН  /  ЛОКАЛЬНЫЕ ПРИРАЩЕНИЯ" : "ПРАВАЯ СИСТЕМА  /  ЭЙЛЕР", _center);
        _center.normal.textColor = demo.IsGimbalLocked ? new Color(1f, 0.46f, 0.25f) : Color.white;
        GUI.Label(new Rect(130, 178, width - 260, 34), demo.IsGimbalLocked
            ? "PITCH близок к ±90°: оси yaw и roll параллельны — gimbal lock"
            : "Нажми 1, затем Q / E: сравни поведение двух дронов", _center);
        float y = height - 234;
        Panel(new Rect(18, y, width - 36, 216));
        Vector3 angles = demo.Angles;
        float column = (width - 90) / 3;
        float yaw = Slider(36, y + 12, column - 20, "Yaw  /  Y", angles.x);
        float pitch = Slider(46 + column, y + 12, column - 20, "Pitch  /  X", angles.y);
        float roll = Slider(56 + 2 * column, y + 12, column - 20, "Roll  /  Z", angles.z);
        if (yaw != angles.x || pitch != angles.y || roll != angles.z) demo.SetAngles(yaw, pitch, roll);
        GUI.Label(new Rect(36, y + 73, 390, 25), Telemetry[0], _small);
        GUI.Label(new Rect(440, y + 73, 330, 25), Telemetry[1], _small);
        GUI.Label(new Rect(780, y + 73, 530, 25), Telemetry[2], _small);
        if (GUI.Button(new Rect(36, y + 108, 170, 32), "1  Pitch = 90°")) demo.ShowLock();
        if (GUI.Button(new Rect(218, y + 108, 150, 32), "R  Сброс")) demo.ResetBoth();
        if (GUI.Button(new Rect(380, y + 108, 255, 32), "2  Режим правой системы"))
            demo.SetMode(demo.Mode == GimblLock.RightMode.QuaternionMode ? GimblLock.RightMode.EulerMode : GimblLock.RightMode.QuaternionMode);
        GUI.Label(new Rect(36, y + 151, width - 75, 25), "Q / E — yaw     W / S — pitch     A / D — roll     Углы также меняются ползунками", _label);
        GUI.Label(new Rect(36, y + 181, width - 75, 25), "Слева фиксированный порядок осей. Справа поворот накапливается вокруг текущих осей объекта.", _small);
    }

    private void DrawFlight(float width, float height)
    {
        Panel(new Rect(18, 132, 370, 215));
        GUI.Label(new Rect(36, 144, 335, 30), "ФИЗИЧЕСКИЙ ПОЛЁТ", _title);
        string[] rows = Telemetry;
        for (int i = 0; i < rows.Length; i++) GUI.Label(new Rect(36, 186 + i * 29, 335, 27), rows[i], _label);
        Panel(new Rect(width - 390, 132, 372, 136));
        GUI.Label(new Rect(width - 370, 144, 340, 32), $"РАМКИ  {_session.Course.Passed} / {_session.Course.Total}", _title);
        GUI.Label(new Rect(width - 370, 188, 340, 28), $"Время  {_session.Course.Elapsed:F1} с", _label);
        GUI.Label(new Rect(width - 370, 222, 340, 28), $"Нечистых попыток  {_session.Course.RejectedPasses}", _small);
        GUI.Label(new Rect(36, height - 157, width - 72, 32), _session.Course.Message, _label);
        Panel(new Rect(18, height - 112, width - 36, 94));
        GUI.Label(new Rect(36, height - 103, width - 75, 26), "W / S — тангаж     A / D — крен     Q / E — рыскание     Space / Left Ctrl — подъём / снижение", _label);
        GUI.Label(new Rect(36, height - 70, width - 75, 26), "R — начать заново     T — стабилизатор вкл. / выкл.     Tab — сравнение вращений", _label);
        GUI.Label(new Rect(36, height - 40, width - 75, 22), "Тяга и моменты приложены к Rigidbody. После наклона дрон движется в сторону наклона.", _small);
    }

    private float Slider(float x, float y, float width, string name, float value)
    {
        GUI.Label(new Rect(x, y, width, 27), $"{name}     {value:+0.0;-0.0;0.0}°", _label);
        return GUI.HorizontalSlider(new Rect(x, y + 39, width, 18), value, -180, 180);
    }
    private void EnsureStyles()
    {
        if (_label != null) return;
        _label = new GUIStyle(GUI.skin.label) { fontSize = 19, normal = { textColor = new Color(0.89f, 0.93f, 0.98f) } };
        _title = new GUIStyle(_label) { fontSize = 23, fontStyle = FontStyle.Bold };
        _small = new GUIStyle(_label) { fontSize = 17, normal = { textColor = new Color(0.69f, 0.77f, 0.85f) } };
        _center = new GUIStyle(_label) { fontSize = 21, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
    }
    private static void Panel(Rect rect)
    {
        Color previous = GUI.color;
        GUI.color = new Color(0.035f, 0.06f, 0.10f, 0.94f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
