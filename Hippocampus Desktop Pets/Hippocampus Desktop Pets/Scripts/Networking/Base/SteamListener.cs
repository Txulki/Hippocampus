using Steamworks;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Base
{
    public class SteamListener : SteamBase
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
            var changedUser = new CSteamID(data.m_ulSteamIDUserChanged);

            if ((EChatMemberStateChange)data.m_rgfChatMemberStateChange ==
                EChatMemberStateChange.k_EChatMemberStateChangeEntered)
            {
                Debug.WriteLine(
                    SteamFriends.GetFriendPersonaName(changedUser) +
                    " joined."
                );
            }
        }

        private void OnSessionRequest(SteamNetworkingMessagesSessionRequest_t data)
        {
            SteamNetworkingMessages.AcceptSessionWithUser(
                ref data.m_identityRemote
            );
        }
    }
}


