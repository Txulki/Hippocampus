using Hippocampus_Desktop_Pets.Scripts.Networking;
using Hippocampus_Desktop_Pets.Scripts.Networking.Client;
using Hippocampus_Desktop_Pets.Scripts.Networking.Server;
using Hippocampus_Desktop_Pets.Scripts.Objects;
using Hippocampus_Desktop_Pets.Scripts.Objects.Pet;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.ApplicationServices;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Schema;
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

        //Primary screen:
        private static Size PrimaryScreenSize = Screen.PrimaryScreen.Bounds.Size;
        //Taskbar height:
        private static Size _taskbarSize = Size.Empty;
        public static Size TaskbarSize { get { return _taskbarSize; } }

        //Pet floor
        public static int PetFloor = 1080;

        //Screen size parameters:
        public const int GAME_AREA_WIDTH = 1920; //Server-side screen size.
        public static float screenRatio = Screen.PrimaryScreen.Bounds.Width / GAME_AREA_WIDTH;

        public static async Task MainLoop()
        {
            StartGame();

            //Screen size calculations.
            RefreshTaskbarSize();
            CalculatePetStand();


           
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
                    // Debug.WriteLine($"Actual FPS: {actualFps:F2}");

                    frameCount = 0;
                    globalStopwatch.Restart();
                }

                // Wait for remaining frame time
                if (remainingTime > TimeSpan.Zero)
                    await Task.Delay(remainingTime);
            }
        }


        //Taskbar size calculate
        private static void RefreshTaskbarSize()
        {
            Rectangle screenBounds = Screen.PrimaryScreen.Bounds;
            Rectangle workspaceBounds = Screen.PrimaryScreen.WorkingArea;

            int taskbarHeight = screenBounds.Height - workspaceBounds.Height;
            int taskbarWidth = screenBounds.Width - workspaceBounds.Width;
            Size taskbarSize = new Size(taskbarWidth, taskbarHeight);
            
            _taskbarSize = taskbarSize;
        }

        //Calculate pet stand position
        private static void CalculatePetStand()
        {
            int taskbarHeight = TaskbarSize.Height;
            int screenSizeHeight = PrimaryScreenSize.Height;
            PetFloor = screenSizeHeight - (taskbarHeight);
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



        private static void StartGame()
        {
            Debug.WriteLine("Starting Game");
            Narrator.Log("Desktop pet starting...");


            //Server start:
            var doRunServer = MessageBox.Show(
                "Would you like to run server?",
                "Only if singleplayer or hosting",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if(doRunServer == DialogResult.Yes)
            {
                Narrator.Log("Starting server");
                sv = new Server();
                sv.StartServer();
            }
            

            //Client start:
            var doRunClient = MessageBox.Show(
                "Would you like to run client?",
                "Spawn pet!",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (doRunClient == DialogResult.Yes)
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
                    self.ConnectClient();
                }
                else
                {
                    Narrator.Log("Did not choose a valid pet name");
                }

            }


            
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
