#nullable enable
using System;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace RCVehicle
{
    [Command("rc")]
    [CommandAlias("rcvehicle")]
    [CommandAlias("remote")]
    [CommandDescription("Включить или отключить дистанционное управление транспортом")]
    public class CommandRC : UnturnedCommand
    {
        public CommandRC(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintMessageAsync("Команда доступна только для игроков на сервере.");
                return;
            }

            // Переключаемся в основной игровой поток Unity перед вызовом API Unturned
            await UniTask.SwitchToMainThread();

            var player = user.Player.Player;
            ulong steamId = player.channel.owner.playerID.steamID.m_SteamID;

            // Если игрок уже управляет машиной — выключаем режим
            if (RCVehiclePlugin.Instance.IsControlling(steamId))
            {
                RCVehiclePlugin.Instance.StopControl(player);
                await user.PrintMessageAsync("<color=yellow>[RC]</color> Дистанционное управление выключено.");
                return;
            }

            float maxDist = RCVehiclePlugin.Instance.Config.MaxControlDistance;

            // Ищем транспорт по направлению взгляда игрока
            Ray ray = new Ray(player.look.aim.position, player.look.aim.forward);
            RaycastInfo hit = DamageTool.raycast(ray, maxDist, RayMasks.VEHICLE, player);

            InteractableVehicle? targetVehicle = hit.vehicle;

            // Если прямого попадания рейкастом нет, ищем ближайшую машину перед игроком
            if (targetVehicle == null)
            {
                float closestDistSqr = 25f * 25f; // в радиусе 25 метров
                foreach (var v in VehicleManager.vehicles)
                {
                    if (v == null || v.isDead || v.isExploded) continue;

                    Vector3 dirToVeh = v.transform.position - player.transform.position;
                    float distSqr = dirToVeh.sqrMagnitude;

                    // Должна быть перед игроком
                    if (distSqr < closestDistSqr && Vector3.Dot(player.look.aim.forward, dirToVeh.normalized) > 0.4f)
                    {
                        closestDistSqr = distSqr;
                        targetVehicle = v;
                    }
                }
            }

            if (targetVehicle == null)
            {
                await user.PrintMessageAsync("<color=red>[RC]</color> Транспорт не найден. Посмотрите на машину и введите /rc снова.");
                return;
            }

            if (targetVehicle.isDead || targetVehicle.isExploded)
            {
                await user.PrintMessageAsync("<color=red>[RC]</color> Эта машина уничтожена.");
                return;
            }

            if (targetVehicle.isDriven)
            {
                await user.PrintMessageAsync("<color=red>[RC]</color> За рулем этой машины уже кто-то сидит.");
                return;
            }

            if (!targetVehicle.checkEnter(player))
            {
                await user.PrintMessageAsync("<color=red>[RC]</color> Машина закрыта ключом.");
                return;
            }

            // Начинаем управление
            RCVehiclePlugin.Instance.StartControl(player, targetVehicle);

            await user.PrintMessageAsync($"<color=green>[RC]</color> Управление машиной <color=yellow>{targetVehicle.asset.FriendlyName}</color> активно!");
            await user.PrintMessageAsync("<color=yellow>[RC]</color> Управляйте клавишами <color=cyan>W/A/S/D</color>. Для выхода введите <color=cyan>/rc</color> повторно.");
        }
    }
}
