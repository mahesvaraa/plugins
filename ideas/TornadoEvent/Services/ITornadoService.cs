using OpenMod.API.Ioc;
using UnityEngine;

namespace TornadoEvent.Services
{
    [Service]
    public interface ITornadoService
    {
        bool IsTornadoActive { get; }
        bool StartTornado(ushort? overrideEffectId = null, string overrideEffectGuid = null);
        bool StartTornadoAt(Vector3 position, ushort? overrideEffectId = null, string overrideEffectGuid = null);
        bool StopTornado();
    }
}
