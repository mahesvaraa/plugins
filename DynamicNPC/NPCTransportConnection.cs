using System;
using System.Net;
using SDG.NetTransport;
using SDG.Unturned;

namespace DynamicNPC
{
    public class NPCTransportConnection : ITransportConnection
    {
        private static int s_NextFakeAddress = 1000;
        private readonly uint m_Address;
        private readonly ushort m_Port;

        public NPCTransportConnection()
        {
            m_Address = (uint)System.Threading.Interlocked.Increment(ref s_NextFakeAddress);
            m_Port = 0;
        }

        public void CloseConnection()
        {
        }

        public bool Equals(ITransportConnection other)
        {
            if (other == null) return false;
            if (ReferenceEquals(this, other)) return true;
            
            other.TryGetIPv4Address(out var otherAddress);
            other.TryGetPort(out var otherPort);
            
            return m_Address == otherAddress && m_Port == otherPort;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as ITransportConnection);
        }

        public override int GetHashCode()
        {
            return (int)m_Address ^ m_Port;
        }

        public IPAddress GetAddress()
        {
            return new IPAddress(m_Address);
        }

        public string GetAddressString(bool withPort)
        {
            var ip = new IPAddress(m_Address).ToString();
            return withPort ? $"{ip}:{m_Port}" : ip;
        }

        public void Send(byte[] buffer, long size, ENetReliability reliability)
        {
            // Do nothing - prevents NotSupportedException from Loopback
        }

        public bool TryGetIPv4Address(out uint address)
        {
            address = m_Address;
            return true;
        }

        public bool TryGetPort(out ushort port)
        {
            port = m_Port;
            return true;
        }

        public bool TryGetSteamId(out ulong steamId)
        {
            steamId = 0;
            return false;
        }
    }
}
