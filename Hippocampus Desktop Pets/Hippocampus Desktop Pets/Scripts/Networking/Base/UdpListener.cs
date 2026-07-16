using Hippocampus_Desktop_Pets.Scripts.Networking;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

//Server
public class UdpListener : UdpBase
{
    private IPEndPoint _listenOn;

    public UdpListener() : this(new NormalEndPoint(new IPEndPoint(IPAddress.Any, 27016)))
    {
    }

    public UdpListener(TEndPoint endpoint) : base(true)
    {
        _listenOn = ((NormalEndPoint)endpoint).ipEndPoint;
        Client = new UdpClient(_listenOn);
    }

    public override void Send(string message, TEndPoint? endpoint = null)
    {
        throw new NotImplementedException();
    }
}
