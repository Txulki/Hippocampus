using Hippocampus_Desktop_Pets.Scripts.Core;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Base
{
    public class SteamListener : ServerConnection
    {
        private Callback<LobbyCreated_t> lobbyCreated;
        private Callback<LobbyEnter_t> lobbyEntered;
        private Callback<LobbyChatUpdate_t> lobbyChatUpdate;

        private Callback<SteamNetworkingMessagesSessionRequest_t> sessionRequest;

        private CSteamID lobbyId;

        public void StartSteamServer()
        {
            lobbyCreated = Callback<LobbyCreated_t>.Create(OnLobbyCreated);
            lobbyChatUpdate = Callback<LobbyChatUpdate_t>.Create(OnLobbyChatUpdate);



            SteamMatchmaking.CreateLobby(
                ELobbyType.k_ELobbyTypeFriendsOnly,
                4
            );
        }

        private void OnLobbyCreated(LobbyCreated_t data)
        {
            if (data.m_eResult != EResult.k_EResultOK)
                return;

            lobbyId = new CSteamID(data.m_ulSteamIDLobby);

            Debug.WriteLine("Lobby created!");

            sessionRequest = Callback<SteamNetworkingMessagesSessionRequest_t>.Create(OnSessionRequest);
        }

        private void OnLobbyChatUpdate(LobbyChatUpdate_t data)
        {
            Debug.WriteLine(":D");
        }

        private void OnSessionRequest(SteamNetworkingMessagesSessionRequest_t data)
        {
            SteamNetworkingMessages.AcceptSessionWithUser(
                ref data.m_identityRemote
            );
        }

        const int k_nSteamNetworkingSend_Unreliable = 0;
        public override async Task<Received?> Receive()
        {
            const int MaxMessages = 1;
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

                    SteamNetworkingMessage_t.Release(messagePtrs[0]);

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
            if (endpoint is not SteamEndPoint) {
                Debug.WriteLine("Not steam end point");
                return;
            }

            SteamEndPoint steamEndPoint = (SteamEndPoint)endpoint;

            if (GameCore.IsCSteamIdSelf(steamEndPoint.steamID))
            {
                GameCore.AddMessageToClient(message);
            }
            else
            {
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
    }
}


