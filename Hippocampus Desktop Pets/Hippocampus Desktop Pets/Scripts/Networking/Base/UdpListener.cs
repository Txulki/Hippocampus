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

    internal double acknowledgementResendTimer;

    public List<ServerClient> connectedUsers = new List<ServerClient>();

    public UdpListener() : this(new IPEndPoint(IPAddress.Any, 27016))
    {
    }

    public UdpListener(IPEndPoint endpoint) : base(true)
    {
        _listenOn = endpoint;
        Client = new UdpClient(_listenOn);
    }


}
