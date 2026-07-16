using Hippocampus_Desktop_Pets.Scripts.Networking;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;


//Client
public class UdpUser : ClientConnection
{
    protected UdpClient Client;
    public int tick = 0;

    private UdpUser() {
        Client = new UdpClient();
        PacketFunctions.udpBase = this;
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

    public static UdpUser ConnectTo(string hostname, int port)
    {
        var connection = new UdpUser();

        try
        {
            connection.Client.Connect(hostname, port);
        }
        catch(Exception e)
        {
            Console.WriteLine("Could not establish connection to the specified host.");
        }
     
        return connection;
    }

    public override void Send(string message)
    {
        var datagram = Encoding.ASCII.GetBytes(message);

        /*if (isServer) Client.Send(datagram, datagram.Length, ((NormalEndPoint)serverEndpoint).ipEndPoint);
        else */
        Client.Send(datagram, datagram.Length);
    }
}

