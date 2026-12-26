using System;
using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// Drives the car of the player between the road and the lift of the garage. The game ticks it on real time before
    /// the camera; a tap makes the running drive faster for both of them.
    /// </summary>
    public class GarageDrive
    {
        private const float DriveTime = 1.1f;
        private const float LiftTime = 0.25f;
        private const float LiftHeight = 0.35f;
        private const float HurryRate = 2.6f;
        private const float PitchPerSpeedChange = 0.05f;
        private const float RollPerSpeed = 0.11f;
        private const float MaxLean = 4f;

        private enum Stage
        {
            Rest,
            LiftDown,
            Drive,
            LiftUp
        }

        private readonly GarageStage _garage;
        private readonly Transform _car;
        private readonly CarInBiome _place;
        private readonly ISoundService _sound;
        private readonly IVibrationService _vibration;
        private readonly GaragePath _path;
        private readonly Vector3 _home;
        private readonly float _roadSpeed;

        private Stage _stage;
        private Action _done;
        private bool _toGarage, _rolling;
        private float _time, _metres, _speed, _lean, _turn, _turnFrom;

        public GarageDrive(Car car, GarageStage garage, GameSettings settings, ISoundService sound, IVibrationService vibration)
        {
            _car = car.transform;
            _place = car.GetComponent<CarInBiome>();
            _garage = garage;
            _sound = sound;
            _vibration = vibration;
            _home = _car.position;
            _path = new GaragePath(_home, garage.Stand);
            _roadSpeed = settings.SpeedGround;
        }

        /// <summary>How long the camera takes to follow one drive.</summary>
        public const float Seconds = DriveTime + LiftTime;

        public bool IsBusy => _stage != Stage.Rest;

        /// <summary>The car stands on the lift.</summary>
        public bool InGarage { get; private set; }

        /// <summary>Metres driven in the last tick, below zero in reverse.</summary>
        public float Step { get; private set; }

        public bool Reversing => IsBusy && _toGarage;

        /// <summary>How much faster than usual everything goes: more than one after a tap.</summary>
        public float Rate { get; private set; } = 1f;

        /// <summary>The scene opens in the garage, with the car already on the lift.</summary>
        public void PutInGarage()
        {
            InGarage = true;
            _metres = _path.Length;
            _garage.SetGate(1f);
            PoseOnLift(LiftHeight);
        }

        public void ToGarage(Action done)
        {
            _garage.MoveGate(1f);
            Begin(true, false, done);
            _stage = Stage.Drive;
        }

        /// <summary>Out of the garage. Rolling: the car comes onto the road at full speed and the run goes on from there.</summary>
        public void ToRoad(bool rolling, Action done)
        {
            Begin(false, rolling, done);
            _stage = Stage.LiftDown;
            _turnFrom = Mathf.DeltaAngle(0f, _turn);
            InGarage = false;
        }

        /// <summary>The finger turns the car on the lift.</summary>
        public void Turn(float degrees)
        {
            if (IsBusy || !InGarage) return;

            _turn += degrees;
            PoseOnLift(LiftHeight);
        }

        private void Begin(bool toGarage, bool rolling, Action done)
        {
            _toGarage = toGarage;
            _rolling = rolling;
            _done = done;
            _time = _speed = _lean = 0f;
            Rate = 1f;
            _place.Lights(true);
            _sound.Play(SoundId.EngineStart);
            _sound.Play(SoundId.DoorOpen);
            _vibration.Play(VibrationId.EngineStart);
        }

        public void Tick(float deltaTime)
        {
            Step = 0f;
            if (!IsBusy) return;

            if (Input.GetMouseButtonDown(0)) Rate = HurryRate;
            deltaTime *= Rate;
            _time += deltaTime;

            switch (_stage)
            {
                case Stage.LiftDown:
                    float down = Mathf.Clamp01(_time / LiftTime);
                    _turn = _turnFrom * (1f - Mathf.SmoothStep(0f, 1f, down));
                    PoseOnLift(LiftHeight * (1f - down));
                    if (down >= 1f) Next(Stage.Drive);
                    break;
                case Stage.Drive:
                    Drive(deltaTime);
                    break;
                case Stage.LiftUp:
                    float up = Mathf.Clamp01(_time / LiftTime);
                    PoseOnLift(LiftHeight * Mathf.SmoothStep(0f, 1f, up));
                    if (up >= 1f) Finish();
                    break;
            }
        }

        private void Drive(float deltaTime)
        {
            float t = Mathf.Clamp01(_time / DriveTime);
            float share = Share(t, _rolling ? _roadSpeed * DriveTime / _path.Length : 0f);
            float metres = _path.Length * (_toGarage ? share : 1f - share);
            Step = _metres - metres;
            _metres = metres;

            if (t >= 1f)
            {
                if (_toGarage)
                {
                    _vibration.Play(VibrationId.DoorSlam);
                    Next(Stage.LiftUp);
                    PoseOnLift(0f);
                }
                else
                {
                    _car.SetPositionAndRotation(_home, Quaternion.identity);
                    _garage.MoveGate(GarageStage.GateAjar);
                    _sound.Play(SoundId.DoorClose);
                    Finish();
                }
                return;
            }

            float speed = deltaTime > 0f ? Step / deltaTime : _speed;
            // The nose dives under the brakes and rises on the gas; the body leans out of the turn.
            float lean = Mathf.Clamp((_speed - speed) / Mathf.Max(deltaTime, 0.001f) * PitchPerSpeedChange, -MaxLean, MaxLean);
            _speed = speed;
            _lean = Mathf.Lerp(_lean, lean, 1f - Mathf.Exp(-deltaTime * 12f));
            var position = _path.At(_metres, out float yaw);
            bool turning = yaw < -1f && yaw > -89f;
            float roll = turning ? Mathf.Clamp(Mathf.Abs(speed) * RollPerSpeed, 0f, MaxLean) * Mathf.Sin(-yaw * 2f * Mathf.Deg2Rad) : 0f;
            _car.SetPositionAndRotation(position, Quaternion.Euler(_lean, yaw, roll));
        }

        /// <summary>From 0 to 1 with a soft start; the end speed is zero, or the given one when the car rolls on.</summary>
        public static float Share(float t, float endSpeed) => t * t * (3f - 2f * t) + endSpeed * t * t * (t - 1f);

        private void PoseOnLift(float height)
        {
            _garage.PoseLift(height, _turn);
            var position = _path.At(_path.Length, out float yaw);
            _car.SetPositionAndRotation(position + Vector3.up * height, Quaternion.Euler(0f, yaw + _turn, 0f));
        }

        private void Next(Stage stage)
        {
            _stage = stage;
            _time = 0f;
        }

        private void Finish()
        {
            _stage = Stage.Rest;
            _turn = 0f;
            Rate = 1f;
            InGarage = _toGarage;
            _place.Lights(false);
            var done = _done;
            _done = null;
            done?.Invoke();
        }
    }
}
