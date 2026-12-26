using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The garage by the road: its gate, the turning lift and the small motion inside. It is a child of the road,
    /// so it stays behind when the run starts, and it goes to sleep at the first wrap of the road.
    /// </summary>
    public class GarageStage : MonoBehaviour
    {
        // In the menu the gate is half up: light and tools show under it.
        public const float GateAjar = 0.45f;

        private const float GateSpeed = 3.2f;
        private const float FanSpeed = 220f;
        private const float LampSwing = 4f;

        [SerializeField, Tooltip("The slats of the gate from the lowest to the highest")]
        private Transform[] slats;
        [SerializeField] private float slatHeight = 1f;
        [SerializeField] private Transform lift;
        [SerializeField] private Transform fan;
        [SerializeField] private Transform[] lamps;
        [SerializeField] private Light glow;
        [SerializeField, Tooltip("Of the glow over the lift, with the gate open")]
        private float glowPower = 20f;

        private Ground _ground;
        private float _gate = GateAjar, _gateTarget = GateAjar;

        /// <summary>The middle of the lift while the car has not left yet.</summary>
        public Vector3 Stand => lift.parent.position;

        [Inject]
        public void Construct(Ground ground)
        {
            _ground = ground;
            _ground.Wrapped += Sleep;
        }

        private void OnDestroy()
        {
            if (_ground != null) _ground.Wrapped -= Sleep;
        }

        private void Start() => PoseGate();

        public void MoveGate(float open) => _gateTarget = open;

        public void SetGate(float open)
        {
            _gate = _gateTarget = open;
            PoseGate();
        }

        public void PoseLift(float height, float yaw)
        {
            lift.localPosition = Vector3.up * height;
            lift.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private void Update()
        {
            float time = Time.time;
            fan.localRotation = Quaternion.Euler(0f, 0f, time * FanSpeed);
            for (int i = 0; i < lamps.Length; i++)
                lamps[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.3f + i * 2f) * LampSwing);

            if (Mathf.Approximately(_gate, _gateTarget)) return;

            _gate = Mathf.MoveTowards(_gate, _gateTarget, Time.deltaTime * GateSpeed);
            PoseGate();
        }

        // Every slat goes up until it is behind the board over the gate, the highest one first.
        private void PoseGate()
        {
            float top = slats.Length * slatHeight;
            for (int i = 0; i < slats.Length; i++)
                slats[i].localPosition = Vector3.up * Mathf.Min(i * slatHeight + _gate * top, top);

            // The lamp hangs just behind the gate: a half-open one would burn white.
            glow.intensity = glowPower * Mathf.InverseLerp(0.7f, 1f, _gate);
        }

        private void Sleep() => gameObject.SetActive(false);
    }
}
