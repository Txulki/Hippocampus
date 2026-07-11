using Hippocampus_Desktop_Pets.Scripts.Core;
using Hippocampus_Desktop_Pets.Scripts.Objects;
using Hippocampus_Desktop_Pets.Scripts.Objects.Pet;
using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace Hippocampus_Desktop_Pets
{
    public partial class MainForm : Form
    {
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
                        e.Graphics.ResetClip();

                        GameObjectType type = gameObject.GetGameObjectType();
                        switch (type)
                        {

                            case GameObjectType.Pet:
                                using (Font font = new Font("Arial", 10, FontStyle.Bold))
                                {
                                    string petName = ((PetObject)gameObject).GetName();
                                    SizeF textSize = e.Graphics.MeasureString(petName, font);

                                    int textX = (objRect.X + (int)(objRect.Width / 2)) - ((int)textSize.Width / 2);
                                    int textY = objRect.Y + objRect.Height + 5;
                                  
                                    
                                    RectangleF bgRect = new RectangleF(textX - 4, textY - 2, textSize.Width + 8, textSize.Height + 4);
                                    e.Graphics.FillRectangle(Brushes.DarkSlateGray, bgRect);
                                    e.Graphics.DrawString(petName, font, Brushes.White, textX, textY);
                                }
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

        /// <summary>
        /// Invalidate all the rects we have saved to invalidate.
        /// </summary>
        public void InvalidateRegion()
        {
            Invalidate(DirtyRegionHandler.toInvalidate);
            DirtyRegionHandler.toInvalidate.MakeEmpty();
        }

        private void StartGameLoop()
        {
            int screenHeight = Screen.PrimaryScreen.Bounds.Height - Screen.PrimaryScreen.WorkingArea.Height;
            GameCore.window = this;
            GameCore.floorY = Screen.PrimaryScreen.Bounds.Height - screenHeight;
            GameCore.screenRatio = Screen.PrimaryScreen.Bounds.Width / GameCore.screenWidthBase;
            Task.Run(() => GameCore.MainLoop());
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            try
            {
                base.OnMouseDown(e);

                Debug.WriteLine("Clicked at position: " + e.Location);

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
                    Debug.WriteLine("Raised left mouse button");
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
