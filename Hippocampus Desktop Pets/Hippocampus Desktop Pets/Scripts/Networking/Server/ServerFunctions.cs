using Hippocampus_Desktop_Pets.Scripts.Core;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
using Hippocampus_Desktop_Pets.Scripts.Networking.Server.NetObject;
using Microsoft.VisualBasic.ApplicationServices;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using static Hippocampus_Desktop_Pets.Scripts.Networking.Server.ServerObjectBehaviour;
using static PacketFunctions;
using static ServerClient;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Server
{
    public static class ServerFunctions
    {
        public static UdpListener server;


        public static int GenerateNewClientID()
        {
            Random rand = new Random();

            int id = 0;
            bool isAlreadyUsed = false;
            while (id == 0 && !isAlreadyUsed)
            {
                id = rand.Next(1, 10000);

                isAlreadyUsed = IsClientAlreadyLoggedInServerById(id);
            }
            return id;
        }

        public static ServerClient GetPlayerFromEndpoint(IPEndPoint endpoint)
        {
            ServerClient player = null;
            foreach (ServerClient client in server.connectedUsers)
            {
                if ((client.endPoint.Equals(endpoint)))
                {
                    player = client;
                }
            }
            return player;
        }

        public static void LoginClient(ref ServerClient client, PetNetObject clObject /*NetObject dummy*/)
        {
            if (client == null || client.id == 0)
            {
                client.id = GenerateNewClientID();
                client.pet = clObject;
                server.connectedUsers.Add(client);
               /* serverPlayer.dummy = dummy;
                serverPlayer.dummyBody = dummy.GetChild<StaticBody3D>(0);*/
            }
        }


        public static void AcknowledgeIfNeeded(PacketData packet, IPEndPoint sender)
        {
            if (PacketFunctions.HasToSendAcknowledgement(packet))
            {
                PacketData ackPacket = PacketFunctions.CreateAcknowledgement(packet.type, packet.millisecondsTimeTag);
                ServerFunctions.Send(ackPacket, sender);
            }
        }

        public static void Send(PacketData packet)
        {
            ServerClient foundClient = GetPlayerFromEndpoint(packet.destination);
            if (foundClient == null) return;
            Task.Delay(150).ContinueWith(o => { SendPacket(packet, foundClient); });
        }

        public static void Send(PacketData packet, IPEndPoint endpoint)
        {
            ServerClient foundClient = GetPlayerFromEndpoint(endpoint);
            if (foundClient == null) return;
            Task.Delay(150).ContinueWith(o => { SendPacket(packet, foundClient); });
        }
        public static void Send(PacketData packet, ServerClient target)
        {
            Task.Delay(150).ContinueWith(o => { SendPacket(packet, target); });
        }

        private static void SendPacket(PacketData packet, ServerClient target)
        {
            packet.destination = target.endPoint;
            server.Send(PacketFunctions.PacketSetupper(packet), target.endPoint);

            if (acknowledgedTypes.Contains<PacketType>(packet.type))
            {
                AcknowledgementRemoveIfLessRelevant(server, packet.type, packet.millisecondsTimeTag);
                server.packetsAwaitingAcknowledgement.Add(packet);
            }

            server.tick++;
        }



        public static void SendToAllBut(PacketData packet, ServerClient exclude)
        {
            foreach (ServerClient clData in server.connectedUsers)
            {
                if (clData.endPoint != exclude.endPoint)
                {
                    Send(packet, clData);
                }
            }
        }

        public static void SendRepeatedWaitingAcknowledgement()
        {
            foreach (PacketData packet in server.packetsAwaitingAcknowledgement)
            {
                server.Send(PacketFunctions.PacketSetupper(packet), packet.destination);
            }
        }

        public static bool isMessageNewestOfSameType(PacketData packet, ServerClient target)
        {
            bool isMessageNewest = false;
            int lastTimeTag = target.typesTimesLog[(int)packet.type].millisecondsTimeTag;

            if (packet.millisecondsTimeTag > lastTimeTag)
            {
                isMessageNewest = true;

                if (packet.millisecondsTimeTag > target.tempTypesTimesLog[(int)packet.type].millisecondsTimeTag)
                {
                    target.tempTypesTimesLog[(int)packet.type] = packet;
                }
            }

            return isMessageNewest;
        }

        public static void SendAllPlayerDataTo(ServerClient clData, int ticks)
        {
            foreach (ServerClient otherClient in server.connectedUsers)
            {
                if (otherClient.endPoint != clData.endPoint)
                {
                    PacketData packet = PacketFunctions.CreatePacket(PacketType.USER_SERVER_SENT_DATA, ref ticks, otherClient.id.ToString(), otherClient.pet.GetName());
                    Send(packet, clData);
                }
            }
        }

        public static void SendToAll(PacketData packet)
        {
            foreach (ServerClient clData in server.connectedUsers)
            {
                Send(packet, clData);
            }
        }

        public static void SendMovementUpdates(int ticks)
        {
            //Movement update format:
            // [0] pet id
            // [1] pet position
            // [2] pet flip
            // [3] pet current animation
            // [4] time tag of the last time pet was dragged
            // [5] id of the client dragging the pet, (-1 if none)
            // [6] boolean indicating if pet is being petted
            long currentServerTicks = DateTime.Now.Ticks;

            foreach (ServerClient clData in server.connectedUsers)
            {
                PetNetObject pet = clData.pet;
                Vector2 petPos = pet.GetPosition();

                int draggerId = -1;
                if (pet.HasDragger()) draggerId = pet.GetDragger().id;

                PacketData packet = PacketFunctions.CreatePacket(PacketType.MOVEMENT_SEND_AUTHORITY_POSITION, ref ticks, clData.id.ToString(),
                    GeneralFunctions.getStringFromVector2(petPos), //Pos
                    pet.IsFlipped().ToString(), //Flipped
                    pet.GetAnim(), //Current animation
                    clData.typesTimesLog[(int)PacketType.MOVEMENT_DRAG].millisecondsTimeTag.ToString(),
                    draggerId.ToString(),
                    pet.Petting.ToString());

                Debug.WriteLine("Dragged by: " + draggerId.ToString());
                    

                //We log in a new entry for each client. This means players will keep the following log:
                //At Time (Amount of DateTime.Now.Ticks), we only had info from player up to TimeTag X, so at that time we know that that player would be seen by other clients in clBody.Position.

                
/*
                CharacterBody3D clBody = clData.clObject.GetChild<CharacterBody3D>(0);
                PacketData packet = PacketFunctions.CreatePacket(PacketType.MOVEMENT_SEND_AUTHORITY_POSITION, ref ticks, clData.id.ToString(),
                    GeneralFunctions.getStringFromVector3(clBody.GlobalPosition),
                    GeneralFunctions.getStringFromVector3(clBody.Rotation),
                    clData.typesTimesLog[(int)PacketType.MOVEMENT_SEND_INPUT].millisecondsTimeTag.ToString());*/

                
                MovementLogEntry newEntry = new MovementLogEntry();
                newEntry.serverTime = currentServerTicks;
                newEntry.pos = pet.GetPosition();
                newEntry.millisecondTag = clData.typesTimesLog[(int)PacketType.MOVEMENT_SEND_INPUT].millisecondsTimeTag;

                clData.movementLog.Add(newEntry);

                if (clData.movementLog.Count > 10)
                {
                    clData.movementLog.RemoveAt(0); //We only keep track of the last 10 packets.
                }

                SendToAll(packet);
            }
        }

        public static void CleanTempLastPacketArrays()
        {
            for (int i = 0; i < server.connectedUsers.Count; i++)
            {
                ServerClient clData = server.connectedUsers[i];
                clData.tempTypesTimesLog = GeneralFunctions.InitializePacketArrayPerType();
            }
        }

        public static void SetUpdateLastPacketArrays()
        {
            for (int i = 0; i < server.connectedUsers.Count; i++)
            {
                ServerClient clData = (ServerClient)server.connectedUsers[i];

                for (int j = 0; j < clData.tempTypesTimesLog.Length; j++)
                {
                    if (clData.tempTypesTimesLog[j].millisecondsTimeTag > clData.typesTimesLog[j].millisecondsTimeTag)
                    {
                        clData.typesTimesLog[j] = clData.tempTypesTimesLog[j];
                    }
                }

                server.connectedUsers[i] = clData;
            }
        }


        // 
        //  MESSAGE TIME ID
        //

        public static bool IsPacketTimeValid(PacketData packet, IPEndPoint endpoint)
        {
            bool timeValid = true;

            IsUserDependentPacketTimeValid(packet, endpoint, ref timeValid);

            return timeValid;
        }

        private static void IsUserDependentPacketTimeValid(PacketData packet, IPEndPoint endpoint, ref bool timeValid)
        {
            timeValid = true;

            ServerClient player = ServerFunctions.GetPlayerFromEndpoint(endpoint);

            if (player != null)
            {
                int lastTimeTag = player.typesTimesLog[(int)packet.type].millisecondsTimeTag;
                if (packet.millisecondsTimeTag <= lastTimeTag)
                {

                    timeValid = false;

                }
                else
                {
                    timeValid = true;
                    if (player.tempTypesTimesLog[(int)packet.type].millisecondsTimeTag <= packet.millisecondsTimeTag)
                    {
                        player.tempTypesTimesLog[(int)packet.type] = packet;
                    }
                }

                //GD.Print("TEMP: " + player.tempTypesTimesLog[(int)packet.type].millisecondsTimeTag + " PACKET: " + packet.millisecondsTimeTag + " TOTAL: " + lastTimeTag);
            }
        }

        //
        //	GET PLAYER IN DIFFERENT WAYS
        //

        public static bool GetClientFromID(int id, out ServerClient foundClient)
        {
            bool isClientIn = false;
            ServerClient toReturn = null;
            foreach (ServerClient clData in server.connectedUsers)
            {
                if (clData.id.Equals(id))
                {
                    isClientIn = true;
                    toReturn = clData;
                }
            }

            foundClient = toReturn;
            return isClientIn;
        }

        public static bool IsClientAlreadyLoggedInServerById(int id)
        {
            return GetClientFromID(id, out ServerClient foundClient);
        }

    }
}
