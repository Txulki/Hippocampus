using Hippocampus_Desktop_Pets.Scripts.Core;
using Hippocampus_Desktop_Pets.Scripts.Networking;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
using Hippocampus_Desktop_Pets.Scripts.Objects.Pet;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Resources;
using System.Runtime.InteropServices.Swift;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Client
{
    public class Client
    {

        public enum ClientStatus
        {
            IDLE = 0,
            CONNECTING = 1,
            CONNECTED = 2
        }

        private UdpUser user = null;

        private bool attemptConnect = false;
        public ClientStatus status = ClientStatus.IDLE;
        private int id;
        private List<PacketData> movementLog = new List<PacketData>();

        public PetClient petClient = null;
        internal double acknowledgementResendTimer;

        private void SetId(int id)
        {
            if (petClient != null) petClient.id = id;
            this.id = id;
        }

        public void ConnectClient()
        {
            var result = MessageBox.Show(
            "Do you want to connect to the REAL hosted server?",
            "Confirm Connection",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

            bool userChoice = result == DialogResult.Yes;

            Narrator.Log("Client connecting to server");
            Debug.WriteLine("Attempting to connect client to server");

            string ip = "127.0.0.1";
            if(userChoice == true)
            {
                ip = "kabutor.zapto.org";
            }
            user = UdpUser.ConnectTo(ip, 27016);
            Debug.WriteLine("Attemped connection");

            ClientFunctions.user = user;
            ClientFunctions.self = this.petClient;

            _ = ListenForMessages();

            status = ClientStatus.CONNECTING;
        }


        private async Task ListenForMessages()
        {
            while (true)
            {
                try
                { 
                    var received = await user.Receive();
                    
                    user.messagesInQueue.Add(received);

                    if (received.Message.Contains("quit"))
                        break;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex.Message);
                }
            }
        }

        private void ReadReceived(string Message)
        {
            //We receive the packet with format:
            //  PackageType  ;   TimeTag   ;  SpecificParts
            //      (int)    ;    (int)     ;   (string[])

            PacketData packet = PacketFunctions.TurnReceivedIntoPacketData(Message); //Process packet parts

            //We got a PacketData struct with the following parameters:
            /* PACKET
             * 
             *  PacketType type -> We get it from the first header int. Determines the type of the message and its purpose.
             *  PacketCategory category -> Mainly for client, tells a client if it is a packet that carries other client's information (Or its own)
             *  string[] messageParts -> All MultipleUserDependent packets have as first item the ID of the client.
             * 
             */

            PacketFunctions.AcknowledgeIfNeeded(packet); //Send acknowledgement if server needs it.

            if (!ClientFunctions.IsPacketTimeValid(packet)) return; //Check if the time ID is correct

            if(packet.type == PacketType.ACKNOWLEDGEMENT)
            {
                Narrator.Log("Client: received acknowledgement");
                PacketFunctions.ProcessAcknowledgement(user, packet);       
            }
            switch (packet.category) //We check the packet category
            {
                case PacketCategory.MULTIPLE_USER_DEPENDENT: //For packets about other clients (Has a client ID in MessageParts[0])
                    ReadMultipleUserDependentPacket(packet);
                    break;
                case PacketCategory.SINGLE_USER_DEPENDENT: //Other types of packets that do not include other client IDs nor info.
                    ReadSingleUserDependentPacket(packet);
                    break;
            }
        }
        
        private void ReadSingleUserDependentPacket(PacketData packet)
        {
            switch (packet.type)
            {
                case PacketType.USER_LOGIN_SERVER_RESPONSE:
                    Narrator.Log("Client: received login response");
                    VerifiedClientStart();

                    int.TryParse(packet.messageParts[0], out int awardedId);
                    this.SetId(awardedId);
                    
                    bool loggedIn = true;
                    break;

                case PacketType.MOVEMENT_END_DRAG:
                    Narrator.Log("Client: Server terminated our drag");

                    if(ClientFunctions.IsClientDraggingPet(petClient, out PetObject draggedPet))
                    {
                        Narrator.Log("Stopped dragging");
                        draggedPet.SetDragger(null);
                    }
                    break;
            }
        }

        private void ReadMultipleUserDependentPacket(PacketData packet)
        {
            PetClient petClient = (PetClient)ClientFunctions.GetPlayerFromNetuserPacketOrReturnPlaceholder(packet);
            bool netPlayerRegistered = petClient != null;

            switch (packet.type)
            {
                case PacketType.MOVEMENT_SEND_AUTHORITY_POSITION:
                    if (netPlayerRegistered)
                    {
                        MovementUpdateProcess(packet);
                    }
                    break;

                case PacketType.USER_SERVER_SENT_DATA:
                    if (!petClient.HasPet())
                    {
                        InstantiateNewMockForPlayer(ref petClient, packet);
                    }
                    break;
            }
        }

        public void ReadMessageQueue()
        {
            while (user.messagesInQueue.Count > 0)
            {
                Received awaitingMessage = user.messagesInQueue.First();

                ReadReceived(awaitingMessage.Message);

                user.messagesInQueue.Remove(awaitingMessage);
            }
        }

        public void AttemptLogin()
        {
            string petname = petClient.getPet().GetName();
            PacketData loginPacket = PacketFunctions.CreatePacket(PacketType.USER_LOGIN_REQUEST, ref user.tick, petname);
            PacketFunctions.Send(loginPacket);
        }

        internal void AcknowledgementUpdater()
        {
            ClientFunctions.SendRepeatedWaitingAcknowledgement();
        }

        private void VerifiedClientStart()
        {
            Console.WriteLine("Client verified");

            status = ClientStatus.CONNECTED;

            /*var scene = ResourceLoader.Load<PackedScene>("res://Scenes/world.tscn");
            GetTree().ChangeSceneToPacked(scene);*/

            /*Node changedScene = GetTree().CurrentScene;
            GD.Print(changedScene);*/

            /*Node player = ResourceLoader.Load<PackedScene>("res://Scenes/player.tscn").Instantiate();
            GetTree().Root.AddChild(player);

            playerObj = player;
            playerBody = playerObj.GetChild<CharacterBody3D>(0);
            playerController = playerObj.GetChild<PlayerController>(0);
            playerController.cl = this;

            HUD = ResourceLoader.Load<PackedScene>("res://Scenes/hud.tscn").Instantiate();
            GetTree().Root.AddChild(HUD);*/
        }
        private void InstantiateNewMockForPlayer(ref PetClient petClient, PacketData packet)
        {
            Console.WriteLine("Other player verified");

            string petName = packet.messageParts[1];
            petClient.CreatePet(petName);
            if(petClient.HasPet())
            {
                ClientFunctions.LogNewNetPlayer(petClient);
            }
            /*Node playerMock = ResourceLoader.Load<PackedScene>("res://Scenes/playerMock.tscn").Instantiate();
            GetTree().Root.AddChild(playerMock);

            netPlayer.clObject = playerMock;
            netPlayer.mock = playerMock.GetChild<MockController>(0);
            netPlayer.mockBody = playerMock.GetChild<CharacterBody3D>(0);
            netPlayer.mockTransform = netPlayer.mock.Transform;*/
            
        }

        public void MovementUpdateProcess(PacketData packet)
        {
            int playerId = int.Parse(packet.messageParts[0]);

            PetObject pet = null;
            if (playerId == id)
            {

                pet = petClient.getPet();
            }
            else
            {
                (bool found, PetClient netObject) = ClientFunctions.GetClientFromID(playerId);
                PetClient clData = (PetClient)netObject;
                if (found)
                {
                    if (clData.HasPet())
                    {
                        pet = clData.getPet();
                    }
                }
            }

            if(pet != null)
            {
                //Narrator.Log("Updating movement of pet with id: " + playerId.ToString());

                //If player is currently dragging pet then the player's movement is authoritative
                bool isDragged = pet.IsBeingDragged(out PetClient draggedBy);
                bool thisDrag = false;
                if (isDragged && draggedBy.id == petClient.id) thisDrag = true;
                
                if(int.TryParse(packet.messageParts[5], out int packetPetController))
                {
                    if (packetPetController == petClient.id)
                    {
                        isDragged = true;
                        thisDrag = true;
                    }
                    else if (packetPetController != -1) isDragged = true;

                }
                

                //First we get the new rotation;
                if(bool.TryParse(packet.messageParts[2], out bool receivedState))
                {
                    pet.oldFlippedState = pet.currentAuthoritativeFlip;
                    pet.currentAuthoritativeFlip = receivedState;
                    pet.flipped = pet.oldFlippedState;
                }

                
                //Dragged by another one and was not dragged before
                if(!thisDrag && isDragged) 
                {
                    //Set the current movement authoritative referents
                    pet.oldPos = pet.GetPosition();
                    pet.oldPosPack = pet.currentAuthoritativePack;
                    pet.currentAuthoritativePack = DateTime.Now;

                    DirtyRegionHandler.InvalidateRectangle(pet.GetValidInvalidateRect());

                    Vector2 oldPosition = new Vector2(pet.oldPos.Item1, pet.oldPos.Item2);
                    Vector2 newPosition = GeneralFunctions.getVector2FromString(packet.messageParts[1]);
                    pet.currentAuthoritativePos = ((int)newPosition.X, (int)newPosition.Y);


                    float moveDist = Vector2.Distance(oldPosition, newPosition);
                    pet.amountToMove = moveDist;

                    if (moveDist < 5 || pet.oldPosPack == DateTime.MinValue)
                    { //Small difference, just teleport{
                        pet.StopInterpolation();
                        pet.SetPositionTo(pet.currentAuthoritativePos.Item1, pet.currentAuthoritativePos.Item2);
                    }
                    else //Big difference, interpolate
                    {
                        
                        TimeSpan diff = pet.currentAuthoritativePack - pet.oldPosPack;
                        Narrator.Log(diff.TotalSeconds + " ");
                        pet.StopInterpolation();
                        pet.StartInterpolation(new Vector2(pet.oldPos.Item1, pet.oldPos.Item2),
                                               new Vector2(pet.currentAuthoritativePos.Item1, pet.currentAuthoritativePos.Item2),
                                               diff.TotalSeconds);
                    }
                    //Animation
                    string serverAnim = packet.messageParts[3];
                    pet.SetAnim(serverAnim);
                }
                //Movement
                else if (!thisDrag && !pet.wasDragged)
                {
                    //Set the current movement authoritative referents
                    pet.oldPos = pet.currentAuthoritativePos;
                    pet.oldPosPack = pet.currentAuthoritativePack;
                    pet.currentAuthoritativePack = DateTime.Now;
                    pet.wasDragged = false;

                    DirtyRegionHandler.InvalidateRectangle(pet.GetValidInvalidateRect());
                    pet.SetPositionTo(pet.oldPos.Item1, pet.oldPos.Item2);

                    Vector2 oldPosition = new Vector2(pet.oldPos.Item1, pet.oldPos.Item2);
                    Vector2 newPosition = GeneralFunctions.getVector2FromString(packet.messageParts[1]);
                    pet.currentAuthoritativePos = ((int)newPosition.X, (int)newPosition.Y);


                    float moveDist = Vector2.Distance(oldPosition, newPosition);
                    pet.amountToMove = moveDist;

                    DirtyRegionHandler.InvalidateRectangle(pet.GetValidInvalidateRect());


                    if (moveDist < 5 || pet.oldPosPack == DateTime.MinValue)
                    { //Small difference, just teleport{*/
                        pet.StopInterpolation();
                        pet.SetPositionTo(pet.currentAuthoritativePos.Item1, pet.currentAuthoritativePos.Item2);
                    }
                    else //Big difference, interpolate
                    {
                        TimeSpan diff = pet.currentAuthoritativePack - pet.oldPosPack;
                        pet.StartInterpolation(new Vector2(pet.oldPos.Item1, pet.oldPos.Item2),
                                               new Vector2(pet.currentAuthoritativePos.Item1, pet.currentAuthoritativePos.Item2),
                                               diff.TotalSeconds);
                    }
                    //Animation
                    string serverAnim = packet.messageParts[3];
                    pet.SetAnim(serverAnim);
                }
                else if(!thisDrag && pet.wasDragged)
                {
                    pet.oldPos = pet.GetPosition();
                    pet.oldPosPack = pet.currentAuthoritativePack;
                    pet.currentAuthoritativePack = DateTime.Now;
                    pet.wasDragged = false;

                    Vector2 oldPosition = new Vector2(pet.oldPos.Item1, pet.oldPos.Item2);
                    Vector2 newPosition = GeneralFunctions.getVector2FromString(packet.messageParts[1]);
                    pet.currentAuthoritativePos = ((int)newPosition.X, (int)newPosition.Y);


                    float moveDist = Vector2.Distance(oldPosition, newPosition);
                    pet.amountToMove = moveDist;

                    DirtyRegionHandler.InvalidateRectangle(pet.GetValidInvalidateRect());


                    if (moveDist < 5 || pet.oldPosPack == DateTime.MinValue)
                    { //Small difference, just teleport{*/
                        pet.StopInterpolation();
                        pet.SetPositionTo(pet.currentAuthoritativePos.Item1, pet.currentAuthoritativePos.Item2);
                    }
                    else //Big difference, interpolate
                    {
                        TimeSpan diff = pet.currentAuthoritativePack - pet.oldPosPack;
                        pet.StartInterpolation(new Vector2(pet.oldPos.Item1, pet.oldPos.Item2),
                                               new Vector2(pet.currentAuthoritativePos.Item1, pet.currentAuthoritativePos.Item2),
                                               diff.TotalSeconds);
                    }
                    //Animation
                    string serverAnim = packet.messageParts[3];
                    pet.SetAnim(serverAnim);

                }
                else if(thisDrag)
                {
                    //Set the current movement authoritative referents.
                    pet.oldPos = pet.GetPosition();
                    pet.oldPosPack = pet.currentAuthoritativePack;
                    pet.currentAuthoritativePack = DateTime.Now;

                    Vector2 oldPosition = new Vector2(pet.oldPos.Item1, pet.oldPos.Item2);
                    Vector2 newPosition = GeneralFunctions.getVector2FromString(packet.messageParts[1]);
                    pet.currentAuthoritativePos = (pet.GetPosition().Item1, pet.GetPosition().Item2);

                    DirtyRegionHandler.InvalidateRectangle(pet.GetValidInvalidateRect());

                    //Animation
                    string serverAnim = packet.messageParts[3];
                    pet.SetAnim(serverAnim);

                    pet.StopInterpolation();
                }

                if(!thisDrag && !isDragged)
                {
                    pet.wasDragged = false;
                }
            }
            else
            {
                Narrator.Log("Movement log: Could not find pet with id: " + playerId.ToString() + " User has id: " + id.ToString());
            }
        }

        public void MovementLogRemovePastEntries(int tagReference)
        {
            List<PacketData> toRemove = new List<PacketData>();
            foreach (PacketData packet in movementLog)
            {
                if (packet.millisecondsTimeTag <= tagReference)
                {
                    toRemove.Add(packet);
                }
            }
            foreach (PacketData remove in toRemove) movementLog.Remove(remove);
        }

        public void MovementLogTickAllEntries(Vector2 setPosition)
        {
            Vector2 totalInput = Vector2.Zero;
            int tickAmount = 0;
            //playerBody.GlobalPosition = setPosition;
            foreach (PacketData packet in movementLog)
            {
                //playerController.CalculateTick(GeneralFunctions.getVector2FromString(packet.messageParts[0]), setPosition, GeneralFunctions.getVector3FromString(packet.messageParts[1]));
                tickAmount++;
            }
        }

        public void LeftClickedScene(MouseEventArgs e)
        {
            Point p = e.Location;

            PetObject clickedPet = null;
            if(ClientFunctions.IsPetInPoint(p, out clickedPet))
            {
                Debug.WriteLine(clickedPet.GetName());
                ClientFunctions.StartDrag(clickedPet);
            }
        }

        public void LeftRaisedScene(MouseEventArgs e)
        {
            Point p = e.Location;

            PetObject draggedPet = null;
            if(ClientFunctions.IsClientDraggingPet(petClient, out draggedPet))
            {
                /*Rectangle petRect = draggedPet.GetRect();
                Point endDragPosition = new Point(p.X - (petRect.Width / 2), 1080 - (p.Y + draggedPet.GetRect().Height / 2));*/

                ClientFunctions.StopDrag(draggedPet);  /*endDragPosition*/
            }
            /*PetObject? raisedPet = ClientFunctions.GetPetInPoint(p);
            if (raisedPet == null) return;*/
        }

        public void MoveLeftClickedScene(MouseEventArgs e)
        {
            Point p = e.Location; //We get the point to drag the pet to

            PetObject draggedPet = null; //Get the currently dragged pet if any
            if (!ClientFunctions.IsClientDraggingPet(petClient, out draggedPet) || !ClientFunctions.draggingLocally) return;

            //Drag package contains.
            // [0] id of owner of dragged pet
            // [1] position to drag it to in pixels 

            Rectangle petRect = draggedPet.GetRect();
            Point dragPosition = new Point(p.X - (petRect.Width / 2), 1080 - (p.Y + draggedPet.GetRect().Height / 2));

            string stringedId = draggedPet.GetOwnerId().ToString();
            PacketData packet = PacketFunctions.CreatePacket(PacketType.MOVEMENT_DRAG, ref user.tick,
            stringedId,
            GeneralFunctions.getStringFromVector2(new Vector2(dragPosition.X, dragPosition.Y)));

            DirtyRegionHandler.InvalidateRectangle(draggedPet.GetValidInvalidateRect());
            draggedPet.SetPositionTo(dragPosition.X, dragPosition.Y);
            

            PacketFunctions.Send(packet, false);
        }

        /*public void SendShootInputToServer(Vector3 cameraRotation)
        {
            Vector3 directionInEulerForDebug = new Vector3(Mathf.RadToDeg(cameraRotation.X), Mathf.RadToDeg(cameraRotation.Y), Mathf.RadToDeg(cameraRotation.Z));
            //GD.Print("Camera angle: " + directionInEulerForDebug);
            Quaternion quat = Quaternion.FromEuler(cameraRotation);
            Vector3 forwardDir = -new Basis(quat).Z;

            Vector3 startPosition = playerBody.GlobalPosition;

            // Calculate the end position for the ray
            float rayLength = 100f; // Define how far you want to shoot the ray
            Vector3 endPosition = startPosition + forwardDir * rayLength;

            // Create the raycast parameters
            var spaceState = GetViewport().World3D.DirectSpaceState;
            var rayQuery = PhysicsRayQueryParameters3D.Create(startPosition, endPosition);

            // Perform the raycast
            var result = spaceState.IntersectRay(rayQuery);

            // Check for collisions
            if (result.Count > 0)
            {
                Node collider = (Node)result["collider"];

                if (collider.Name == "MockCharacterBody3D" || collider.Name == "PlayerMock")
                {
                    Vector3 position = (Vector3)result["position"];

                    PacketData shootPacket = PacketFunctions.CreatePacket(PacketType.WEAPON_SHOOT, ref user.tick,
                   serverLastKnownMovementTag.ToString(),
                   GeneralFunctions.getStringFromVector3(forwardDir));
                    //For example a time tag of '68' would mean that the server has to check what were other clients doing when this one had tag 68.
                    PacketFunctions.Send(shootPacket);
                }


                // Additional logic for what happens when a target is hit
            }

            //GD.Print("Forward Vector Z: " + forwardDir);


        }*/
    }
}
