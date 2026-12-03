#nullable enable
using System;
using SDG.Unturned;
using UnityEngine;

namespace RCVehicle
{
    public class RCVehicleController : MonoBehaviour
    {
        public Player Player { get; private set; } = null!;
        public InteractableVehicle TargetVehicle { get; private set; } = null!;
        public RCVehicleConfiguration Config { get; private set; } = null!;

        private Rigidbody? _vehicleRb;
        private float _fuelTimer;

        public event Action<RCVehicleController>? OnDisconnected;

        public void Initialize(Player player, InteractableVehicle vehicle, RCVehicleConfiguration config)
        {
            Player = player;
            TargetVehicle = vehicle;
            Config = config;

            _vehicleRb = vehicle.GetComponent<Rigidbody>();

            if (_vehicleRb != null)
            {
                _vehicleRb.isKinematic = false;
                _vehicleRb.useGravity = true;
                _vehicleRb.WakeUp();
            }

            // Включаем нормальное сцепление покрышек с дорогой (в ваниле у пустых машин стоит 0.25 — скольжение как по льду)
            ApplyTireGrip(isRCActive: true);

            // Замораживаем игрока на месте
            Player.movement.sendPluginSpeedMultiplier(0f);
        }

        private void OnDestroy()
        {
            // Возвращаем игроку нормальную скорость передвижения при выходе
            if (Player != null && Player.movement != null)
            {
                Player.movement.sendPluginSpeedMultiplier(1f);
            }

            // Возвращаем колесам ванильное состояние (ручник и ванильную жесткость 0.25)
            ApplyTireGrip(isRCActive: false);
        }

        /// <summary>
        /// Переключение жесткости сцепления шин (stiffness).
        /// В Unturned у пустых машин stiffness = 0.25 (лед). При RC ставим нормальное сцепление (1.8 - 2.0).
        /// </summary>
        private void ApplyTireGrip(bool isRCActive)
        {
            if (TargetVehicle == null || TargetVehicle.tires == null) return;

            float targetSidewaysStiffness = isRCActive ? 2.0f : 0.25f;
            float targetForwardStiffness = isRCActive ? 2.0f : 0.25f;

            foreach (var tire in TargetVehicle.tires)
            {
                if (tire != null && tire.wheel != null)
                {
                    WheelFrictionCurve side = tire.wheel.sidewaysFriction;
                    side.stiffness = targetSidewaysStiffness;
                    tire.wheel.sidewaysFriction = side;

                    WheelFrictionCurve fwd = tire.wheel.forwardFriction;
                    fwd.stiffness = targetForwardStiffness;
                    tire.wheel.forwardFriction = fwd;

                    if (!isRCActive)
                    {
                        tire.wheel.motorTorque = 0f;
                        tire.wheel.brakeTorque = TargetVehicle.asset != null ? TargetVehicle.asset.brake * 0.25f : 150f;
                        tire.wheel.steerAngle = 0f;
                    }
                }
            }
        }

        private void FixedUpdate()
        {
            if (Player == null || Player.life.isDead || TargetVehicle == null || TargetVehicle.isDead || TargetVehicle.isExploded)
            {
                StopControl();
                return;
            }

            // Проверка дистанции управления
            float sqrDistance = (Player.transform.position - TargetVehicle.transform.position).sqrMagnitude;
            if (sqrDistance > Config.MaxControlDistance * Config.MaxControlDistance)
            {
                StopControl();
                return;
            }

            // Если кто-то сел за руль
            if (TargetVehicle.isDriven)
            {
                StopControl();
                return;
            }

            if (_vehicleRb == null)
            {
                _vehicleRb = TargetVehicle.GetComponent<Rigidbody>();
                if (_vehicleRb == null)
                {
                    return;
                }
            }

            if (_vehicleRb.isKinematic)
            {
                _vehicleRb.isKinematic = false;
                _vehicleRb.useGravity = true;
            }
            if (_vehicleRb.IsSleeping())
            {
                _vehicleRb.WakeUp();
            }

            // Считываем оси ввода игрока:
            // move.x: A (-1) / D (1)
            // move.z: S (-1) / W (1)
            float inputX = Player.movement.move.x;
            float inputY = Player.movement.move.z;

            bool hasFuel = !TargetVehicle.usesFuel || TargetVehicle.fuel > 0;
            bool isMovingInput = Mathf.Abs(inputY) > 0.05f;
            bool isSteeringInput = Mathf.Abs(inputX) > 0.05f;

            // 1. Управление колесами
            if (TargetVehicle.tires != null)
            {
                int steerableWheelCount = Mathf.Min(2, TargetVehicle.tires.Length);

                for (int i = 0; i < TargetVehicle.tires.Length; i++)
                {
                    var tire = TargetVehicle.tires[i];
                    if (tire == null || tire.wheel == null) continue;

                    // Руление: поворачиваем ТОЛЬКО передние колеса (0 и 1)
                    if (i < steerableWheelCount)
                    {
                        // Плавный угол руления
                        tire.wheel.steerAngle = inputX * 28f;
                    }
                    else
                    {
                        tire.wheel.steerAngle = 0f;
                    }

                    // Газ и тормоз
                    if (hasFuel && isMovingInput)
                    {
                        tire.wheel.brakeTorque = 0f;
                        if (tire.isPowered)
                        {
                            tire.wheel.motorTorque = inputY * 700f;
                        }
                    }
                    else
                    {
                        tire.wheel.motorTorque = 0f;
                        // Когда педаль газа отпущена — мягкое торможение
                        tire.wheel.brakeTorque = 150f;
                    }
                }
            }

            // 2. Умеренная вспомогательная продольная тяга для преодоления подъемов
            if (hasFuel && isMovingInput)
            {
                if (_vehicleRb.velocity.magnitude < Config.MaxSpeed)
                {
                    Vector3 assistForce = TargetVehicle.transform.forward * (inputY * 6f);
                    _vehicleRb.AddForce(assistForce, ForceMode.Acceleration);
                }

                // Расход топлива
                if (Config.ConsumeFuel && TargetVehicle.usesFuel)
                {
                    _fuelTimer += Time.fixedDeltaTime;
                    if (_fuelTimer >= 1f)
                    {
                        _fuelTimer = 0f;
                        ushort burnAmount = (ushort)Mathf.Max(1, Mathf.RoundToInt(Config.FuelBurnRate));
                        TargetVehicle.askBurnFuel(burnAmount);
                    }
                }
            }

            // 3. Сетевая синхронизация Unturned
            TargetVehicle.lastUpdatedPos = Vector3.zero;
        }

        public void StopControl()
        {
            OnDisconnected?.Invoke(this);
            Destroy(this);
        }
    }
}
