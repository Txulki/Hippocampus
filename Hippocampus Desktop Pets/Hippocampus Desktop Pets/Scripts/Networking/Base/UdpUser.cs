using Hippocampus_Desktop_Pets.Scripts.Networking;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;


//Client
public class UdpUser : UdpBase
{
    public int tick = 0;

    private UdpUser() : base(false) { }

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

    public void Send(string message)
    {
        var datagram = Encoding.ASCII.GetBytes(message);

        if (isServer) Client.Send(datagram, datagram.Length, ((NormalEndPoint)serverEndpoint).ipEndPoint);
        else Client.Send(datagram, datagram.Length);
    }
}

