using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Base
{
    public abstract class Connection
    {
        public List<Received> messagesInQueue = new List<Received>();
        public List<PacketData> packetsAwaitingAcknowledgement = new List<PacketData>();
        public PacketData[] mainTypesTimesLog = GeneralFunctions.InitializePacketArrayPerType();

        public TEndPoint serverEndpoint;


        public int tick = 0;
        public bool isServer = false;
        public bool isLocal = false;

        //Client only
        public List<PetClient> clientsInServer = new List<PetClient>();

        public List<ServerClient> connectedUsers = new List<ServerClient>();
        public double acknowledgementResendTimer;

        public abstract Task<Received?> Receive();
        public abstract void Send(string message, TEndPoint? endpoint = null);
    }
}
