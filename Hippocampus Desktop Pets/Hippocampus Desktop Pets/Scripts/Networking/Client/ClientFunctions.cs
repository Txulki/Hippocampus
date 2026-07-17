using Hippocampus_Desktop_Pets.Scripts.Core;
using Hippocampus_Desktop_Pets.Scripts.Networking;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
using Hippocampus_Desktop_Pets.Scripts.Objects;
using Hippocampus_Desktop_Pets.Scripts.Objects.Pet;
using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Xml.Schema;
using static PacketFunctions;

public static class ClientFunctions
{
	public static ClientConnection user;
    public static PetClient self;


    public static bool draggingLocally = false;

    /// <summary>
    /// setups the UdpUser (Client) reference.
    /// </summary>
    /// <param name="u"></param>
    public static void SetupClientFunctions(UdpUser u)
	{
		user = u;
	}

	public static void SendRepeatedWaitingAcknowledgement()
	{
        for(int i = 0; i < user.packetsAwaitingAcknowledgement.Count; i++)
        {
            PacketData packet = user.packetsAwaitingAcknowledgement[i];
            PacketFunctions.Send(packet, true);
        }
	}

	public static PetClient GetCreatedClientDataFromPacket(PacketData packet)
	{
        PetClient createdData = new PetClient(int.Parse(packet.messageParts[0]));

		return createdData;
	}

    public static PetClient GetPlayerFromNetuserPacketOrReturnPlaceholder(PacketData packet)
    {
        int id = int.Parse(packet.messageParts[0]);

        (bool found, PetClient player) = GetClientFromID(id);

        if (!found) player = new PetClient(id);

        return player;
    }

    // 
    //  MESSAGE TIME ID
    //

    public static bool IsPacketTimeValid(PacketData packet)
    {
        bool timeValid = true;

        switch (packet.category)
        {
            case PacketCategory.SINGLE_USER_DEPENDENT:
                IsSingleUserDependentPacketTimeValid(packet, ref timeValid);
                break;

            case PacketCategory.MULTIPLE_USER_DEPENDENT:
                IsMultipleUserDependentPacketTimeValid(packet, ref timeValid);
                break;
        }

        return timeValid;
    }

    private static void IsSingleUserDependentPacketTimeValid(PacketData packet, ref bool timeValid)
    {
        timeValid = false;
        int lastTimeTag = user.mainTypesTimesLog[(int)packet.type].millisecondsTimeTag;

        if (packet.millisecondsTimeTag > lastTimeTag)
        {
            timeValid = true;
            user.mainTypesTimesLog[(int)packet.type] = packet;
        }
    }

    private static void IsMultipleUserDependentPacketTimeValid(PacketData packet, ref bool timeValid)
    {
        timeValid = true;

        PetClient player = ClientFunctions.GetPlayerFromNetuserPacketOrReturnPlaceholder(packet);

        if (player.HasPet())
        {
            int lastTimeTag = player.typesTimesLog[(int)packet.type].millisecondsTimeTag;
            if (packet.millisecondsTimeTag <= lastTimeTag)
            {
                timeValid = false;
                player.typesTimesLog[(int)packet.type] = packet;
            }
        }
    }



    //
    //	GET PLAYER IN DIFFERENT WAYS
    //

    public static (bool, PetClient) GetClientFromID(int id)
    {
        bool isClientIn = false;
        PetClient toReturn = null;
        foreach (PetClient clData in user.clientsInServer)
        {
            if (clData.id.Equals(id))
            {
                isClientIn = true;
                toReturn = clData;
            }
        }

        return (isClientIn, toReturn);
    }

    public static bool IsClientAlreadyLoggedInServerById(int id)
    {
        (bool alreadyLoggedIn, PetClient netPlayer) = GetClientFromID(id);
        return alreadyLoggedIn;
    }

    //
    //	REGISTER A NET PLAYER
    //

    public static void LogNewNetPlayer(PetClient toLog)
    {
        user.clientsInServer.Add(toLog);
        Narrator.Log("Logging user with id: " + toLog.id);
    }


    public static bool IsPetInPoint(Point p, out PetObject petInPoint)
    {
        PetObject selfPet = self.getPet();
        if(selfPet != null)
        {
            if (selfPet.GetRect().Contains(p))
            {
                petInPoint = selfPet;
                return true;
            }
        }
        List<PetObject> petsInPoint = new List<PetObject>();
        for(int i = 0; i < user.clientsInServer.Count; i++)
        {
            PetObject pet = user.clientsInServer[i].getPet();
            if (pet.GetRect().Contains(p))
            {
                petsInPoint.Add(pet);
            }
        }
        if (petsInPoint.Count == 0)
        {
            petInPoint = null;
            return false;
        }
        else {
            petInPoint = petsInPoint[0];
            return true; 
        } 
    }

    public static bool IsClientDraggingPet(PetClient client, out PetObject draggedPet)
    {
        if (self.HasPet())
        {
            PetObject selfPet = self.getPet();
           
            if (selfPet.IsBeingDraggedByClient(client))
            {
                draggedPet = selfPet;
                return true;
            }
        }
        
        for(int i = 0; i < user.clientsInServer.Count; i++)
        {
            PetObject pet = user.clientsInServer[i].getPet();
            if (pet.IsBeingDraggedByClient(client))
            {
                draggedPet = pet;
                return true;
            }
        }

        draggedPet = null;
        return false;
    }

    //Particle system:
    public static void InstantiateParticle(string json, int x, int y)
    {
        Particle particle = new Particle(json, x, y, new ParticleSettings { AngleBounds = (-20, 20), Lifetime = 1.2f, OffsetBoundsX = (-30, 30), OffsetBoundsY = (-15, -10), SpeedBounds = (0, 0) });
        GameCore.toAddObjects.Add(particle);
    }

    public static void PettingParticle(int x, int y)
    {
        InstantiateParticle("Particle_Heart", x, y);
    }

    public static void StartDrag(PetObject pet)
    {
        if (pet.IsBeingDragged(out PetClient dragger) == false)
        {
            draggingLocally = true;
            PacketData packet = PacketFunctions.CreatePacket(PacketType.MOVEMENT_START_DRAG, ref user.tick, pet.GetOwnerId().ToString());
            PacketFunctions.Send(packet, false);

            //Since it is not being dragged by anyone we will temporarily set it as dragged for our benefit.
            pet.SetDragger(self);
        }
    }

    public static void StopDrag(PetObject pet/*, Point endDragPosition*/)
    {
        PetObject draggedPet = null;
        if (IsClientDraggingPet(self, out draggedPet))
        {
            WorldCoord petWorldPos = pet.WorldPosition;
            PacketData packet = PacketFunctions.CreatePacket(PacketType.MOVEMENT_END_DRAG, ref user.tick, pet.GetOwnerId().ToString(), petWorldPos.ToString());
            PacketFunctions.Send(packet, false);
        }
    }    

    public static Point GetScreenScaledPoint(Point p)
    {
        float ratio = GameCore.ScreenRatio;
        Point scaled = new Point((int)Math.Round(p.X * ratio), (int)Math.Round(p.Y * ratio));
        return scaled;
    }

}
