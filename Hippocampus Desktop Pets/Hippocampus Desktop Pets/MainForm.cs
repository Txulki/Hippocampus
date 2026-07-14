using Hippocampus_Desktop_Pets.Scripts.Core;
using Hippocampus_Desktop_Pets.Scripts.Objects;
using Hippocampus_Desktop_Pets.Scripts.Objects.Pet;
using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace Hippocampus_Desktop_Pets
{
    public partial class MainForm : Form
    {
        public static readonly object GameLock = new();
        private readonly Font _petNameFont = new Font("Arial", 10, FontStyle.Bold);
        public MainForm()
        {
            InitializeComponent();
            StartGameLoop();
        }

        public void OnPaint(object Sender, PaintEventArgs e)
        {
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;


            if (!this.GetTopLevel())
            {
                this.TopMost = true;
                this.SetTopLevel(true);
            }


            lock(GameLock)
            {
                foreach (GameObject gameObject in GameCore.gameObjects)
                {
                    try
                    {
                        if (gameObject.render)
                        {
                            Rectangle objRect = gameObject.GetRect();
                            Rectangle drawRect = objRect;
                            drawRect.Intersect(Screen.PrimaryScreen.WorkingArea);

                            e.Graphics.DrawImageUnscaledAndClipped(gameObject.GetSprite(), drawRect);
                            // e.Graphics.ResetClip();

                            GameObjectType type = gameObject.GetGameObjectType();
                            switch (type)
                            {

                                case GameObjectType.Pet:
                                    string petName = ((PetObject)gameObject).GetName();
                                    SizeF textSize = e.Graphics.MeasureString(petName, _petNameFont);

                                    int textX = (objRect.X + (int)(objRect.Width / 2)) - ((int)textSize.Width / 2);
                                    int textY = objRect.Y + objRect.Height + 5;


                                    RectangleF bgRect = new RectangleF(textX - 4, textY - 2, textSize.Width + 8, textSize.Height + 4);
                                    e.Graphics.FillRectangle(Brushes.DarkSlateGray, bgRect);
                                    e.Graphics.DrawString(petName, _petNameFont, Brushes.White, textX, textY);
                                    break;
                            }
                        }
                    }
                    catch (Exception exception)
                    {
                        Debug.WriteLine(exception.Message);
                    }
                }
            }
        }

        /// <summary>
        /// Invalidate all the rects we have saved to invalidate.
        /// </summary>
        public void InvalidateRegion()
        {
            lock(GameLock)
            {
                Invalidate(DirtyRegionHandler.toInvalidate);

                DirtyRegionHandler.invalidateSemaphore.WaitOne();
                DirtyRegionHandler.toInvalidate.MakeEmpty();
                DirtyRegionHandler.invalidateSemaphore.Release();
            }
        }

        private void StartGameLoop()
        {
            int screenHeight = Screen.PrimaryScreen.Bounds.Height - Screen.PrimaryScreen.WorkingArea.Height;
            GameCore.window = this;
            GameCore.PetFloor = Screen.PrimaryScreen.Bounds.Height - screenHeight;
            GameCore.screenRatio = Screen.PrimaryScreen.Bounds.Width / GameCore.GAME_AREA_WIDTH;
            Task.Run(() => GameCore.MainLoop());
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            try
            {
                base.OnMouseDown(e);


                if (e.Button == MouseButtons.Left) //Clicking
                {
                    if (GameCore.IsClientUp())
                    {
                        GameCore.self.LeftClickedScene(e);
                    }
                }
            }
            catch(Exception error)
            {
                Trace.TraceError(error.Message);
            }

        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            try
            {
                base.OnMouseUp(e);

                if(e.Button == MouseButtons.Left)
                {
                    if(GameCore.IsClientUp())
                    {
                        GameCore.self.LeftRaisedScene(e);
                    }
                }
            }
            catch(Exception error)
            {
                Trace.TraceError(error.Message);
            }

        }

        private long _lastSend;
        private const int SEND_INTERVAL_MS = 33;
        protected override void OnMouseMove(MouseEventArgs e)
        {
            try
            {
                base.OnMouseMove(e);

                if (GameCore.IsClientUp())
                {
                    long now = Environment.TickCount64;

                    if (now - _lastSend > SEND_INTERVAL_MS)
                    {
                        _lastSend = now;
                        GameCore.self.MoveLeftClickedScene(e);
                    }
                }
            }
            catch(Exception error)
            {
                Trace.TraceError(error.Message);
            }
            
        }
    }
}
