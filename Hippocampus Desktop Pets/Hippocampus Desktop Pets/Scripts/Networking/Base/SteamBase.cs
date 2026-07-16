using Steamworks;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Base
{
    public class SteamBase : Connection
    {
        const int k_nSteamNetworkingSend_Unreliable = 0;
        public override async Task<Received?> Receive()
        {
            const int MaxMessages = 32;
            nint[] messagePtrs = new nint[MaxMessages];

            while (true)
            {
                int count = SteamNetworkingMessages.ReceiveMessagesOnChannel(
                    0,
                    messagePtrs,
                    MaxMessages);

                if (count > 0)
                {
                    SteamNetworkingMessage_t msg =
                        Marshal.PtrToStructure<SteamNetworkingMessage_t>(messagePtrs[0]);

                    byte[] buffer = new byte[msg.m_cbSize];
                    Marshal.Copy(msg.m_pData, buffer, 0, buffer.Length);

                    string text = Encoding.UTF8.GetString(buffer);

                    return new Received
                    {
                        Message = text,
                        Sender = new SteamEndPoint(msg.m_identityPeer.GetSteamID()),
                    };
                }

                await Task.Delay(1);
            }
        }

        public override void Send(string message, TEndPoint? endpoint = null)
        {
            SteamEndPoint steamEndPoint = (SteamEndPoint)serverEndpoint;

            byte[] data = Encoding.UTF8.GetBytes(message);
            GCHandle handle = GCHandle.Alloc(data, GCHandleType.Pinned);

            SteamNetworkingIdentity identity = new SteamNetworkingIdentity();
            identity.SetSteamID64(steamEndPoint.steamID.m_SteamID);

            try
            {
                IntPtr ptr = handle.AddrOfPinnedObject();
                EResult result = SteamNetworkingMessages.SendMessageToUser(
                    ref identity,
                    ptr,
                    (uint)data.Length,
                    k_nSteamNetworkingSend_Unreliable,
                    0
                );

                if (result != EResult.k_EResultOK)
                {
                    Debug.WriteLine($"Send failed: {result}");
                }
            }
            finally
            {
                handle.Free();
            }
        }
    }

    public class SteamworksHelper()
    {
        public static void InitSteamworks(out bool success)
        {
            try
            {
                if (!SteamAPI.Init())
                {
                    Debug.WriteLine("Failed to initialize Steam.");
                    success = false;
                }
                else success = true;
            }
            catch(Exception e)
            {
                Debug.WriteLine("Steam Init error: " + e.ToString());
                success = false;
            }
        }
    }
}
