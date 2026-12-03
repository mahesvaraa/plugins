using UEssentialsOpenMod.Extensions;
using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using UEssentialsOpenMod.Services;
using UnityEngine;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("chatcolor")]
    [CommandDescription("Changes your chat color.")]
    [CommandSyntax("<hex|r g b|reset>")]
    [RegisterCommandPermission("uessentials.chatcolor")]
    public class CommandChatColor : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IChatColorService m_ChatColorService;

        public CommandChatColor(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IChatColorService chatColorService,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_ChatColorService = chatColorService;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var user = Context.Actor as UnturnedUser;
            if (user == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            await CheckPermissionAsync("uessentials.chatcolor");

            string firstParam = Context.Parameters[0].ToLower();

            if (firstParam == "reset")
            {
                if (m_ChatColorService.RemoveColor(user.SteamId.m_SteamID))
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CHATCOLOR_RESET"]);
                }
                else
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CHATCOLOR_RESET"]); // Even if not found, say it's reset
                }
                return;
            }

            Color color;
            if (Context.Parameters.Count == 1)
            {
                // HEX format
                string hex = firstParam;
                if (!hex.StartsWith("#")) hex = "#" + hex;
                
                if (ColorUtility.TryParseHtmlString(hex, out color))
                {
                    m_ChatColorService.SetColor(user.SteamId.m_SteamID, color);
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CHATCOLOR_SUCCESS", hex]);
                }
                else
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CHATCOLOR_INVALID"]);
                }
            }
            else if (Context.Parameters.Count == 3)
            {
                // R G B format
                if (byte.TryParse(Context.Parameters[0], out byte r) &&
                    byte.TryParse(Context.Parameters[1], out byte g) &&
                    byte.TryParse(Context.Parameters[2], out byte b))
                {
                    color = new Color32(r, g, b, 255);
                    m_ChatColorService.SetColor(user.SteamId.m_SteamID, color);
                    string hex = "#" + ColorUtility.ToHtmlStringRGB(color);
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CHATCOLOR_SUCCESS", hex]);
                }
                else
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CHATCOLOR_INVALID"]);
                }
            }
            else
            {
                throw new CommandWrongUsageException(Context);
            }
        }
    }
}
