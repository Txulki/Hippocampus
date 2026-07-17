using Hippocampus_Desktop_Pets.Scripts.Networking;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
using Hippocampus_Desktop_Pets.Scripts.Networking.Client;
using Hippocampus_Desktop_Pets.Scripts.Networking.Server;
using Hippocampus_Desktop_Pets.Scripts.Objects;
using Hippocampus_Desktop_Pets.Scripts.Objects.Pet;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.ApplicationServices;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Schema;
using static System.Net.Mime.MediaTypeNames;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TextBox;

namespace Hippocampus_Desktop_Pets.Scripts.Core
{
    public static class GameCore
    {
        public static MainForm? window;

        public static List<GameObject> gameObjects = new List<GameObject>();
        public static List<GameObject> toRemoveObjects = new List<GameObject>();
        public static List<GameObject> toAddObjects = new List<GameObject>();


        public static Server sv = null;
        public static Client self = null;

        public static Random random = new Random();

        private static Callback<GameLobbyJoinRequested_t> gameLobbyJoinRequested;
        private static Callback<LobbyEnter_t> lobbyEntered;
        public enum NetworkMode
        {
            Steam,
            Normal,
        }
        private static NetworkMode networkMode = NetworkMode.Normal;
        private static CSteamID steamID = CSteamID.Nil;

        //Primary screen:
        private static Size PrimaryScreenSize = Screen.PrimaryScreen.Bounds.Size;

        //Taskbar height:
        public static Size TaskbarSize { get {
                Rectangle screenBounds = Screen.PrimaryScreen.Bounds;
                Rectangle workspaceBounds = Screen.PrimaryScreen.WorkingArea;

                int taskbarHeight = screenBounds.Height - workspaceBounds.Height;
                int taskbarWidth = screenBounds.Width - workspaceBounds.Width;
                return new Size(taskbarWidth, taskbarHeight);
            } 
        }

        //Pet floor
        public static int PetFloor
        {
            get
            {
                int taskbarHeight = TaskbarSize.Height;
                int screenSizeHeight = PrimaryScreenSize.Height;
                return(screenSizeHeight - (taskbarHeight));
            }
        }

        //Screen size parameters:
        public const int GAME_WORLD_WIDTH = 1920; //Server-side screen size.
        public const int GAME_WORLD_HEIGHT = 1080;
        public const float GAME_ASPECT_RATIO = (float)GAME_WORLD_WIDTH / GAME_WORLD_HEIGHT;
        public static float ObjectScaleModifier;
        private static float ScreenAspectRatio { get { return (float)PrimaryScreenSize.Width / PrimaryScreenSize.Height; } }

        private static int _worldWidthDifference = 0;
        private static int _worldHeightDifference = 0;
        public static int GameWorldWidthOffset { get { return _worldWidthDifference; } set { if (value >= 0) _worldWidthDifference = value; } }
        public static int GameWorldHeightOffset { get { return _worldHeightDifference; } set { if (value >= 0) _worldHeightDifference = value; } }

        public static float ScreenRatio = 1;

        public static async Task MainLoop()
        {
            //Object scale modifier
            float differenceWithStandardX = PrimaryScreenSize.Width / 1920f;
            float differenceWithStandardY = PrimaryScreenSize.Height / 1080f;

            ObjectScaleModifier = Math.Min(differenceWithStandardX, differenceWithStandardY);

            //Offsets and black bars
            if (ScreenAspectRatio > GAME_ASPECT_RATIO + 0.05f) //The screen is wider in proportion than the game.
            {
                GameWorldWidthOffset = (int)Math.Round((float)PrimaryScreenSize.Width - (float)(PrimaryScreenSize.Height / GAME_ASPECT_RATIO)) / 2;
                ScreenRatio = (float)PrimaryScreenSize.Height / (float)GAME_WORLD_HEIGHT;
                GameWorldHeightOffset = 0;
            }
            else if(ScreenAspectRatio < GAME_ASPECT_RATIO - 0.05f) //The screen is shorter in proportion than the game.
            {
                GameWorldWidthOffset = 0;
                GameWorldHeightOffset = (int)Math.Round((float)PrimaryScreenSize.Height - (float)(PrimaryScreenSize.Width / GAME_ASPECT_RATIO));
                ScreenRatio = (float)PrimaryScreenSize.Width / (float)GAME_WORLD_WIDTH;
            }
            else
            {
                ScreenRatio = (float)PrimaryScreenSize.Height / (float)GAME_WORLD_HEIGHT;
            }

                // GameWorldWidthOffset = (GAME_WORLD_WIDTH - (int)Math.Round(PrimaryScreenSize.Width * ScreenRatio)) / 2;
                StartGame();
           
            int targetFps = 60;
            TimeSpan frameDuration = TimeSpan.FromSeconds(1.0 / targetFps);

            Stopwatch globalStopwatch = Stopwatch.StartNew();
            Stopwatch frameStopwatch = Stopwatch.StartNew(); // Start it immediately

            int frameCount = 0;
            double actualFps = 0;

            TimeSpan lastFrameTime = frameStopwatch.Elapsed;

            while (true)
            {
                TimeSpan frameStart = frameStopwatch.Elapsed; // Capture frame start time
                double deltaTime = (frameStart - lastFrameTime).TotalSeconds;
                lastFrameTime = frameStart; // Update for next frame

                SteamAPI.RunCallbacks();
                FrameLogic(deltaTime);

                // Calculate elapsed time for the frame
                TimeSpan elapsedTime = frameStopwatch.Elapsed - frameStart;
                TimeSpan remainingTime = frameDuration - elapsedTime;

                // Increment frame count
                frameCount++;

                // FPS Calculation every second
                if (globalStopwatch.Elapsed.TotalSeconds >= 1.0)
                {
                    actualFps = frameCount / globalStopwatch.Elapsed.TotalSeconds;

                    frameCount = 0;
                    globalStopwatch.Restart();
                }

                // Wait for remaining frame time
                if (remainingTime > TimeSpan.Zero)
                    await Task.Delay(remainingTime);
            }
        }

        private static void FrameLogic(double deltaTime)
        {
            ProcessGameObjects(deltaTime);
            if (sv != null)
            {
                sv.Step(deltaTime);
            }

            if(self != null)
            {
                if (self.status == Client.ClientStatus.CONNECTING || self.status == Client.ClientStatus.CONNECTED)
                {
                    self.ProcessTimers(deltaTime);
                    self.ReadMessageQueue();

                    if (GeneralFunctions.isTimerOverTimeoutDelta(ref self.acknowledgementResendTimer, deltaTime, 0.1f))
                    {
                        self.AcknowledgementUpdater();

                        if (self.status == Client.ClientStatus.CONNECTING && self.status != Client.ClientStatus.CONNECTED)
                        {
                            self.AttemptLogin();
                        }
                    }
                }
            }

        }

        private static void ProcessGameObjects(double deltaTime)
        {
            foreach (GameObject gameObject in gameObjects)
            {
                lock(MainForm.GameLock)
                {
                    gameObject.FrameUpdate();
                    gameObject.MovementUpdate(deltaTime);

                    if (gameObject.render)
                    {
                        Rectangle toInvalidate = gameObject.GetRect();
                        toInvalidate.X = toInvalidate.X - 2;
                        toInvalidate.Width = toInvalidate.Width + 2;
                        DirtyRegionHandler.InvalidateRectangle(toInvalidate);
                    }
                }
            }

            lock(MainForm.GameLock)
            {
                foreach (GameObject toRemove in toRemoveObjects)
                {
                    if (gameObjects.Contains(toRemove)) gameObjects.Remove(toRemove);
                }

                foreach (GameObject toAdd in toAddObjects)
                {
                    if (toAdd != null && !gameObjects.Contains(toAdd)) gameObjects.Add(toAdd);
                }
            }

            toRemoveObjects.Clear();
            toAddObjects.Clear();

            window.Invoke(() => window.InvalidateRegion());
        }

        private async static Task StartGame()
        {
            Debug.WriteLine("Starting Game");
            Narrator.Log("Desktop pet starting...");


            networkMode = NetworkMode.Normal;
            SteamworksHelper.InitSteamworks(out bool success);
            if(success)
            {
                //Run with Steamworks:
                var doRunSteamworks = MessageBox.Show(
                    "USE STEAM",
                    "If not uses IP:ADDRESS",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                );
                if (doRunSteamworks == DialogResult.Yes)
                {
                    networkMode = NetworkMode.Steam;
                    steamID = SteamUser.GetSteamID();
                }
            }

            //Server start:
            var doRunServer = MessageBox.Show(
                "Would you like to run server?",
                "Only if singleplayer or hosting",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (doRunServer == DialogResult.Yes)
            {
                HostWithParams(networkMode);
            }
            else
            {
                if (NetworkMode.Steam == networkMode)
                {
                    gameLobbyJoinRequested =
                        Callback<GameLobbyJoinRequested_t>.Create(OnGameLobbyJoinRequested);

                    lobbyEntered =
                        Callback<LobbyEnter_t>.Create(OnLobbyEntered);
                }
                else
                {
                    var doRunClient = MessageBox.Show(
                        "Would you like to run client?",
                        "Spawn pet!",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (doRunClient == DialogResult.Yes)
                    {
                        RunClientWithParams(NetworkMode.Normal, null);
                    }
                }
            }
        }

        private static void HostWithParams(NetworkMode mode)
        {
            Narrator.Log("Starting server");
            sv = new Server();
            sv.StartServer(mode);

            if (mode == NetworkMode.Normal)
            {
                //Client start:
                var doRunClient = MessageBox.Show(
                    "Would you like to run client?",
                    "Spawn pet!",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (doRunClient == DialogResult.Yes)
                {
                    RunClientWithParams(mode, null);
                }
            }
            else if(mode == NetworkMode.Steam)
            {
                RunClientWithParams(mode, steamID);
            }
        }

        private static void RunClientWithParams(NetworkMode mode, CSteamID? connectTo = null)
        {
            string petnameInput = Interaction.InputBox(
                    "Enter pet name:",
                    "Spawn Pet",
                    "Bob");

            if (!string.IsNullOrWhiteSpace(petnameInput))
            {
                string chosenPet = "cat";
                Narrator.Log("Instantiating pet of type: " + chosenPet);
                PetObject cat = new PetObject(chosenPet, petnameInput, 500, 0);
                PetClient petClient = new PetClient(cat);
                gameObjects.Add(cat);

                Narrator.Log("Starting client");
                self = new Client();
                self.petClient = petClient;

                if (mode == NetworkMode.Normal) self.ConnectClient(mode);
                else if (mode == NetworkMode.Steam) self.ConnectSteamClient((CSteamID)connectTo);
            }
            else
            {
                Narrator.Log("Did not choose a valid pet name");
            }
        }

        private static void OnGameLobbyJoinRequested(GameLobbyJoinRequested_t data)
        {
            Debug.WriteLine("Received lobby invite!");

            SteamMatchmaking.JoinLobby(data.m_steamIDLobby);
        }

        private static void OnLobbyEntered(LobbyEnter_t data)
        {
            CSteamID lobbyId = new CSteamID(data.m_ulSteamIDLobby);

            Debug.WriteLine("Joined lobby!");

            //The lobby owner is the host.
            CSteamID host = SteamMatchmaking.GetLobbyOwner(lobbyId);

            RunClientWithParams(networkMode, host);
        }

        //LOOPBACK CONNECTION HAS TO BE TROUGH GAMECORE
        public static void AddMessageToServer(string msg)
        {
            if(networkMode == NetworkMode.Steam)
            {
                if (sv != null)
                {
                    Received Message = new Received
                    {
                        Message = msg,
                        Sender = new SteamEndPoint(steamID),
                    };

                    sv.connection.messagesInQueue.Add(Message);
                }
            }
        }

        public static void AddMessageToClient(string msg)
        {
            if(networkMode == NetworkMode.Steam)
            {
                if(self != null)
                {
                    Received Message = new Received
                    {
                        Message = msg,
                        Sender = new SteamEndPoint(steamID)
                    };

                    self.connection.messagesInQueue.Add(Message);
                }
            }
        }

        public static bool IsCSteamIdSelf(CSteamID id)
        {
            return id.Equals(steamID);
        }

        public static bool IsClientUp()
        {
            return (self != null);
        }

        //GameObject creating helper method
        public static GameObject CreateGameObject(string name, int x, int y)
        {
            try
            {
                GameObject createdObj = new GameObject(name, x, y);
                return createdObj;
            }
            catch(Exception e)
            {
                Debug.WriteLine("Failed at creating object with name: " + name);
                return null;
            }
        }

        public static void DeleteGameObject(GameObject obj)
        {
            if (gameObjects.Contains(obj))
            {
                gameObjects.Remove(obj);
            }
        }
    }
}
