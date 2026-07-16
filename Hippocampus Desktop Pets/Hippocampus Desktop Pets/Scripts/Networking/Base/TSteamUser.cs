using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Base
{
    public class TSteamUser : SteamBase
    {
        public TSteamUser(SteamEndPoint endpoint)
        {
            serverEndpoint = endpoint;
        }
    }
}
