#nullable enable
using OpenMod.API.Commands;
using UEssentialsOpenMod.Configuration;

namespace UEssentialsOpenMod.Commands
{
    public interface ITextCommand : ICommand
    {
        TextCommandData CommandData { get; }
    }
}
