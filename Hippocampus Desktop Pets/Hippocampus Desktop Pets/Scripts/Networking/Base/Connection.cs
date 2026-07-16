using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Base
{
    public enum PacketType
    {
        USER_LOGIN_REQUEST = 0,
        USER_LOGIN_SERVER_RESPONSE = 1,
        USER_SERVER_SENT_DATA = 2,
        REFUSE_CONNECTION = 3,
        ACKNOWLEDGEMENT = 4,

        MOVEMENT_SEND_INPUT = 5,
        MOVEMENT_SEND_AUTHORITY_POSITION = 6,

        MOVEMENT_START_DRAG = 7,
        MOVEMENT_END_DRAG = 8,
        MOVEMENT_DRAG = 9,

        PETTING = 10,
    }

    public struct PacketData
    {
        public TEndPoint destination; //Only really for server I guess...

        public PacketType type;
        public PacketCategory category;

        public int millisecondsTimeTag;
        public string[] messageParts;
    }

    public enum PacketCategory
    {
        SINGLE_USER_DEPENDENT = 0,
        MULTIPLE_USER_DEPENDENT = 1,
    }

    public struct Received
    {
        public TEndPoint Sender;
        public string Message;
    }


    public abstract class SharedConnection
    {
        public List<Received> messagesInQueue = new List<Received>();
        public List<PacketData> packetsAwaitingAcknowledgement = new List<PacketData>();
        public PacketData[] mainTypesTimesLog = GeneralFunctions.InitializePacketArrayPerType();

        public int tick = 0;
    }
    public abstract class ClientConnection : SharedConnection
    {
        public TEndPoint serverEndpoint;

        
        public bool isLocal = false;

        //Client only
        public List<PetClient> clientsInServer = new List<PetClient>();

        public abstract Task<Received?> Receive();
        public abstract void Send(string message);
    }

    public abstract class ServerConnection : SharedConnection
    {
        //Server only
        public List<ServerClient> connectedUsers = new List<ServerClient>();
        public double acknowledgementResendTimer;

        public abstract Task<Received?> Receive();
        public abstract void Send(string message, TEndPoint? endpoint = null);
    }
}
