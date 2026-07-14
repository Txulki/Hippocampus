using Hippocampus_Desktop_Pets.Scripts.Core;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
using Hippocampus_Desktop_Pets.Scripts.Networking.Server.NetObject;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Server
{
    public class Server 
    {
        UdpListener sv;

        bool running = false;
        int tick = 0;

        double deltaSinceLastPos = 0.0f;

        double updatePositionTimer = 0f;
        private async Task ListenForMessages()
        {
            while (true)
            {
                Received received = await sv.Receive();

                sv.messagesInQueue.Add(received);
                // GD.Print("server:" + received.Message);

                if (received.Message == "quit")
                    break;
            }
        }

        // Called every frame. 'delta' is the elapsed time since the previous frame.
        public void Step(double delta)
        {
            deltaSinceLastPos += delta;
            if (running)
            {
                if (GeneralFunctions.isTimerOverTimeoutDelta(ref sv.acknowledgementResendTimer, delta, 0.1f))
                {
                    AcknowledgementUpdater();
                    tick++;
                }

                if (GeneralFunctions.isTimerOverTimeoutDelta(ref updatePositionTimer, delta, 0.1f))
                {
                    ReadMessageQueue();
                    tick++;

                    //Pet movement and behaviour 
                    ServerObjectBehaviour.UpdatePetBehaviour(deltaSinceLastPos);
                    //Send the pet movement updates
                    ServerFunctions.SendMovementUpdates(tick);

                    deltaSinceLastPos = 0.0f;
                }
            }
        }

        public void StartServer()
        {
            sv = new UdpListener();
            _ = ListenForMessages();
            ServerFunctions.server = sv;
            ServerObjectBehaviour.server = sv;

            /*var scene = ResourceLoader.Load<PackedScene>("res://Scenes/world.tscn");
            GetTree().ChangeSceneToPacked(scene);*/

            running = true;

            Console.WriteLine("Server is running");
        }

        private void ReadMessageQueue()
        {
            if (sv.messagesInQueue.Count > 0)
            {
                ServerFunctions.CleanTempLastPacketArrays();
                List<Received> toRemove = new List<Received>();
                //There are messages awaiting to be read.

                for(int i = 0; i < sv.messagesInQueue.Count; i++)
                {
                    Received awaitingMessage = sv.messagesInQueue[i];
                    toRemove.Add(awaitingMessage);
                    ReadReceived(awaitingMessage.Message, awaitingMessage.Sender);
                }

                foreach (Received messageToRemove in toRemove)
                {
                    sv.messagesInQueue.Remove(messageToRemove);
                }
                ServerFunctions.SetUpdateLastPacketArrays();
            }
        }

        private void AcknowledgementUpdater()
        {
            ServerFunctions.SendRepeatedWaitingAcknowledgement();
        }

        private void ReadReceived(string Message, IPEndPoint Sender)
        {
            Received received = new Received();
            received.Message = Message;
            received.Sender = Sender;

            bool loggedIn = false;

            //We receive the packet with format:
            //  PackageType  ;   TimeTag   ;  SpecificParts
            //      (int)    ;    (int)     ;   (string[])

            PacketData packet = PacketFunctions.TurnReceivedIntoPacketData(Message);
            //Narrator.Log("server received: " + Message + " type: " + packet.type);

            Narrator.Log("Server received: " + packet.type.ToString());

            //We got a PacketData struct with the following parameters:
            /* PACKET
             * 
             *  PacketType type -> We get it from the first header int. Determines the type of the message and its purpose.
             *  PacketCategory category -> Mainly for client, tells a client if it is a packet that carries other client's information (Or its own)
             *  string[] messageParts -> All MultipleUserDependent packets have as first item the ID of the client.
             * 
             */

            ServerClient client = (ServerClient)ServerFunctions.GetPlayerFromEndpoint(Sender);
            if (client == null) client = new ServerClient(received.Sender);
            else
            {
                loggedIn = true;
            }

            ServerFunctions.AcknowledgeIfNeeded(packet, received.Sender);

            if (!ServerFunctions.IsPacketTimeValid(packet, client.endPoint))
            {
                return;
            }

            switch (packet.type)
            {
                case PacketType.USER_LOGIN_REQUEST:
                    if (!loggedIn)
                    {
                        Narrator.Log("Server: confirming user's login request");
                        Debug.WriteLine("CONFIRMING LOGIN");
                        /*Node clObject = ResourceLoader.Load<PackedScene>("res://Scenes/playerServerMock.tscn").Instantiate();
                        GetTree().Root.AddChild(clObject);*/

                        /*Node dummy = ResourceLoader.Load<PackedScene>("res://Scenes/dummy.tscn").Instantiate();
                        GetTree().Root.AddChild(dummy);*/

                        string petName = packet.messageParts[0];
                        Narrator.Log("server received pet with name: " + petName);

                        PetNetObject petNetObj = new PetNetObject(petName);

                        ServerFunctions.LoginClient(ref client, petNetObj);
                        PacketData toSend = PacketFunctions.CreatePacket(PacketType.USER_LOGIN_SERVER_RESPONSE, ref tick, client.id.ToString(), petName);
                        ServerFunctions.Send(toSend, client);

                        PacketData toSendToOtherUsers = PacketFunctions.CreatePacket(PacketType.USER_SERVER_SENT_DATA, ref tick, client.id.ToString(), petName);
                        ServerFunctions.SendToAllBut(toSendToOtherUsers, client);

                        ServerFunctions.SendAllPlayerDataTo(client, tick);

                        Debug.WriteLine("Server: Confirmed login");
                    }
                    break;
                case PacketType.MOVEMENT_START_DRAG:
                    if (loggedIn)
                    {
                        StartDrag(client, packet);
                        Debug.WriteLine("Client attempting drag");
                    } break;
                case PacketType.MOVEMENT_END_DRAG:
                    if (loggedIn)
                    {
                        StopDrag(client, packet);
                        Debug.WriteLine("Client stoping drag");
                    }
                    break;
                case PacketType.MOVEMENT_DRAG:
                    if (loggedIn)
                    {
                        Drag(client, packet);
                    }
                    break;
                case PacketType.PETTING:
                    if (loggedIn)
                    {
                        Petting(client, packet);
                        Debug.WriteLine("Client petting pet");
                    }
                    break;
                case PacketType.ACKNOWLEDGEMENT:
                    Narrator.Log("Server: received acknowledgement");
                    PacketFunctions.ProcessAcknowledgement(sv, packet);
                    break;


                default:
                    break;
            }

        }

        //Drag functions
        private void StartDrag(ServerClient client, PacketData packet)
        {
            int dragId = int.Parse(packet.messageParts[0]);
            Debug.WriteLine($"StartDrag: {client.id} -> pet {dragId}");
            ServerClient foundClient = null;
            ServerFunctions.GetClientFromID(dragId, out foundClient);

            PetNetObject pet = foundClient.pet;
            if (!pet.HasDragger() || (pet.HasDragger() && dragId == client.id))
            {
                pet.SetDragger(client);
            }
        }

        private void SendEndDragPacket(ServerClient client)
        {
            PacketData endDragPacket = PacketFunctions.CreatePacket(PacketType.MOVEMENT_END_DRAG, ref tick, "");
            ServerFunctions.Send(endDragPacket, client);
        }
        private void StopDrag(ServerClient client, PacketData packet)
        {
            int dragId = int.Parse(packet.messageParts[0]);
            Debug.WriteLine($"StopDrag: {client.id}");
            ServerClient foundClient = null;
            ServerFunctions.GetClientFromID(dragId, out foundClient);

            //New drag position:
            Vector2 dragPos = GeneralFunctions.getVector2FromString(packet.messageParts[1]);
            Debug.WriteLine("Drag of pet with id: " + dragId + " with pos: " + dragPos.ToString());

            PetNetObject pet = foundClient.pet;
            
            if(pet.HasDragger() && pet.GetDragger().id == client.id)
            {
                pet.SetPosition(dragPos);
                pet.SetDragger(null);
                SendEndDragPacket(client);
            }
        }
        private void Drag(ServerClient client, PacketData packet)
        {
            //Get the client ID that wants to drag the pet.
            int dragId = int.Parse(packet.messageParts[0]);
            //New drag position:
            Vector2 dragPos = GeneralFunctions.getVector2FromString(packet.messageParts[1]); 

            ServerClient foundClient = null;
            ServerFunctions.GetClientFromID(dragId, out foundClient);
            if(foundClient == null) {
                Narrator.Log("Drag(ServerClient, PacketData) found client is null");
                return;  
            }

            PetNetObject pet = foundClient.pet;
            if(pet.HasDragger() && pet.GetDragger().id == client.id)
            {
                pet.SetPosition(dragPos);
            }
            else
            {
                SendEndDragPacket(client);
            }
        }

        //Petting
        private void Petting(ServerClient client, PacketData packet)
        {
            //Get the client ID of the owner of the petted pet
            int dragId = int.Parse(packet.messageParts[0]);

            //If petted pet's owner is not null
            if(ServerFunctions.GetClientFromID(dragId, out ServerClient foundClient) && foundClient != null)
            {
                PetNetObject petObj = foundClient.pet;
                petObj.Petting = true;
            }
        }
    }
}
