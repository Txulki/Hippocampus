using Hippocampus_Desktop_Pets.Scripts.Core;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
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

	public abstract class UdpBase : Connection
	{
		protected UdpClient Client;

        protected UdpBase(bool isServer)
		{
			Client = new UdpClient();
			PacketFunctions.udpBase = this;
			this.isServer = isServer;
		}

		public override async Task<Received?> Receive()
		{
			var result = await Client.ReceiveAsync();

			return new Received()
			{
				Message = Encoding.ASCII.GetString(result.Buffer, 0, result.Buffer.Length),
				Sender = new NormalEndPoint(result.RemoteEndPoint)
			};
			

        }

		public override void Send(string message, TEndPoint? endpoint = null)
		{
			var datagram = Encoding.ASCII.GetBytes(message);

            if(isServer) Client.Send(datagram, datagram.Length, ((NormalEndPoint)endpoint).ipEndPoint);
			else Client.Send(datagram, datagram.Length);
		}
    }


}