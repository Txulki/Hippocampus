using Hippocampus_Desktop_Pets.Scripts.Networking;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
using Hippocampus_Desktop_Pets.Scripts.Networking.Server.NetObject;
using System.Net;
using System.Numerics;

public class ServerClient : NetObject
{
    public struct MovementLogEntry
    {
        public long serverTime;
        public Vector2 pos;
        public int millisecondTag;

        public MovementLogEntry(long serverTime, Vector2 pos, int millisecondTag)
        {
            this.serverTime = serverTime;
            this.pos = pos;
            this.millisecondTag = millisecondTag;
        }
    }

    internal IPEndPoint endPoint;
    internal int id;
    internal PetNetObject pet;

    public List<MovementLogEntry> movementLog = new List<MovementLogEntry>();

    public ServerClient(IPEndPoint sender)
    {
        this.endPoint = sender;
    }

    public PacketData[] typesTimesLog { get; set; } = GeneralFunctions.InitializePacketArrayPerType();
    public PacketData[] tempTypesTimesLog { get; set; } = GeneralFunctions.InitializePacketArrayPerType();
}