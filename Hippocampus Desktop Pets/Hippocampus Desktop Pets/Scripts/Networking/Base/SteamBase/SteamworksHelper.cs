using Steamworks;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Base
{
    public class SteamworksHelper()
    {
        public static void InitSteamworks(out bool success)
        {
            try
            {
                if (!SteamAPI.Init())
                {
                    Debug.WriteLine("Failed to initialize Steam.");
                    success = false;
                }
                else success = true;
            }
            catch(Exception e)
            {
                Debug.WriteLine("Steam Init error: " + e.ToString());
                success = false;
            }
        }
    }
}
