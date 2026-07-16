using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Base
{
    public abstract class TEndPoint
    {
       
    }

    public class NormalEndPoint : TEndPoint
    {
        public IPEndPoint ipEndPoint;

        public NormalEndPoint(IPEndPoint endpoint)
        {
            this.ipEndPoint = endpoint;
        }

        public override bool Equals(object? obj)
        {
            return obj is NormalEndPoint normalEnd && normalEnd.ipEndPoint.Equals(ipEndPoint);
        }

        public override int GetHashCode()
        {
            return ipEndPoint.GetHashCode();
        }
    }

    public class SteamEndPoint : TEndPoint
    {
        public CSteamID steamID;
        public SteamEndPoint(CSteamID steamID)
        {
            this.steamID = steamID;
        }

        public override bool Equals(object? obj)
        {
            return obj is SteamEndPoint steamEnd && steamEnd.steamID.Equals(steamID);
        }

        public override int GetHashCode()
        {
            return steamID.GetHashCode();
        }
    }

    public class EmptyEndPoint : TEndPoint
    {
        public static EmptyEndPoint Empty()
        {
            return new EmptyEndPoint();
        }
    }
}
