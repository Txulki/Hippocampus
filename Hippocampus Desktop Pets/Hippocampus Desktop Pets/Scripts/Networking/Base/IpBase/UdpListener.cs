using Hippocampus_Desktop_Pets.Scripts.Networking;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

//Server
public class UdpListener : ServerConnection
{
    protected UdpClient Client;
    private IPEndPoint _listenOn;

    public UdpListener() : this(new NormalEndPoint(new IPEndPoint(IPAddress.Any, 27016)))
    {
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

    public UdpListener(TEndPoint endpoint) 
    {
        PacketFunctions.udpBase = (SharedConnection)this;

        _listenOn = ((NormalEndPoint)endpoint).ipEndPoint;
        Client = new UdpClient(_listenOn);
    }

    public override void Send(string message, TEndPoint? endpoint = null)
    {
        var datagram = Encoding.ASCII.GetBytes(message);

        /*if (isServer) */
        Client.Send(datagram, datagram.Length, ((NormalEndPoint)endpoint).ipEndPoint);
        //else Client.Send(datagram, datagram.Length);
    }

}
