using Hippocampus_Desktop_Pets.Scripts.Core;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Objects
{
    public enum GameObjectType
    {
        Default = 0, 
        Pet = 1
    }
    public class GameObject
    {
        public Image sprite;
        public Rectangle rect;

        protected GameObjectType type = GameObjectType.Default;

        public Dictionary<string, List<Image>> animations;
        public Dictionary<string, List<Image>> animationsFlipped;
        public Dictionary<string, int> animationSpeeds;

        private int x, y;
        public (int, int) GetPosition()
        {
            return (x, y);
        }

        public int currentFrame = 0;
        public string currentAnimation = "";

        public int frameCyclesLeft = 0;
        public int animationFrameCycles = 0;

        public double VelocityX = 0; //Pixels per second I guess
        public double VelocityY = 0;
        public double TempMovementX = 0;
        public double TempMovementY = 0;

        public bool moving = false;

        public bool render = true;

        private int height;
        

        private bool animated = true;

        public DateTime currentAuthoritativePack = DateTime.MinValue;
        public (int, int) currentAuthoritativePos = (0, 0);
        public bool flipped = false;
        public bool currentAuthoritativeFlip = false;

        public DateTime oldPosPack = DateTime.MinValue;
        public (int, int) oldPos = (0, 0); 
        public bool oldFlippedState = false;
        public bool wasDragged = false;

        private Vector2 interpolateVelocity = Vector2.Zero;
        private bool interpolate = false;
        private Vector2 interpolateEndPos = Vector2.Zero;
        private double interpolateTime = 0.0f;

        private double currentInterpolateTime;

        public float amountToMove = 0;

        public Rectangle GetRect() { return rect; }
        public Image GetSprite() { return sprite; }

        public void SetGameObjectType(GameObjectType type) { this.type = type; }
        public GameObjectType GetGameObjectType() { return type; }


        public GameObject(string objectJson, int x, int y, GameObjectType type) :  this(objectJson, x, y)
        {
            this.type = type;
        }

        public GameObject(string objectJson, int x, int y)
        {
            string fileContent = File.ReadAllText("Objects/" + objectJson + ".json");
            var gameObjectData = JsonConvert.DeserializeObject<GameObjectData>(fileContent);
            height = gameObjectData.Height;

            rect = new Rectangle()
            {
                X = x,
                Y = GameCore.floorY - y - (int)(gameObjectData.Height * 4 * GameCore.screenRatio) + 2,
                Width = (int)(gameObjectData.Width * GameCore.screenRatio * 4),
                Height = (int)(gameObjectData.Height * GameCore.screenRatio * 4)
            };

            currentAuthoritativePos= (x, y);
            oldPos = (x, y);

            animations = new Dictionary<string, List<Image>>();

            foreach (var animation in gameObjectData.Animations)
            {
                List<Image> animationFrames = new List<Image>();
                foreach (var framePath in animation.Value)
                {
                    Image original = Image.FromFile("Assets/" + framePath + ".png");
                    Image scaled = ResizeImage(original, (int)(original.Width * GameCore.screenRatio * 4), (int)(original.Height * GameCore.screenRatio * 4));
                    animationFrames.Add(scaled);
                }
                animations.Add(animation.Key, animationFrames);
            }

            animationSpeeds = new Dictionary<string, int>();
            foreach (string anim in gameObjectData.Animations.Keys)
            {
                int speed = 0;
                gameObjectData.AnimationSpeeds.TryGetValue(anim, out speed);
                animationSpeeds.Add(anim, speed);
            }

            currentAnimation = animations.Keys.First();  // Default to the first animation
            currentFrame = 0;

            List<Image> currentAnim;
            animations.TryGetValue(currentAnimation, out currentAnim);
            sprite = currentAnim[0];

            GenerateFlippedAnimations();
        }

        public void GenerateFlippedAnimations()
        {
            animationsFlipped = new Dictionary<string, List<Image>>();

            foreach (var kvp in animations)
            {
                string key = kvp.Key;
                List<Image> originalFrames = kvp.Value;

                List<Image> flippedFrames = new List<Image>();

                foreach (var img in originalFrames)
                {
                    // Create a copy so you don't modify the original
                    Bitmap flipped = new Bitmap(img);
                    flipped.RotateFlip(RotateFlipType.RotateNoneFlipX);

                    flippedFrames.Add(flipped);
                }

                animationsFlipped[key] = flippedFrames;
            }
        }

        public virtual void SpecialRender()
        {

        }

        public void SetPositionTo(int x, int y)
        {
            this.rect.X = x;
            this.rect.Y = GameCore.floorY - y - (int)(height * 4 * GameCore.screenRatio) + 2;
            this.x = x;
            this.y = y;
        }
        public virtual void FrameUpdate()
        {
            if (!animated) return;
            frameCyclesLeft--;
            if (frameCyclesLeft <= 0)
            {
                animationSpeeds.TryGetValue(currentAnimation, out frameCyclesLeft);

                List<Image> currentAnim = null;
                if (!flipped) animations.TryGetValue(currentAnimation, out currentAnim);
                else animationsFlipped.TryGetValue(currentAnimation, out currentAnim);

                if (++currentFrame > currentAnim.Count - 1)
                {
                    currentFrame = 0;
                }


                sprite = currentAnim[currentFrame];
            }
        }

        public void ChangeAnimTo(string animName)
        {
            currentAnimation = animName;
            animationSpeeds.TryGetValue(currentAnimation, out frameCyclesLeft);
            currentFrame = 0;

            List<Image> currentAnimFrames;
            animations.TryGetValue(currentAnimation, out currentAnimFrames);
            sprite = currentAnimFrames[currentFrame];
        }

        //MOVEMENT FUNCTIONS
        public void StopMovement()
        {
            VelocityX = 0;
            VelocityY = 0;
            moving = false;
            TempMovementX = 0;
            TempMovementY = 0;
        }

        public void MovementUpdate(double deltaTime) 
        {
            /* TempMovementX += (double)VelocityX * deltaTime;
             if(TempMovementX >= 1)
             {
                 int change = (int)TempMovementX / 1;
                 rect.X = rect.X + change;
                 TempMovementX -= change;
             }*/

            if (this.interpolate)
            {
                Interpolate(this.interpolateVelocity, deltaTime);
            }
           
        }

        private void DisplaceX(double moveX)
        {
            TempMovementX += moveX;
            if (TempMovementX >= 1 || TempMovementX <= -1)
            {
                int change = (int)TempMovementX;
                SetPositionTo(x + change, y);
                TempMovementX -= change;
            }
        }
        private void DisplaceY(double moveY)
        {
            TempMovementY += moveY;
            if (TempMovementY >= 1 || TempMovementY <= -1)
            {
                int change = (int)TempMovementY / 1;
                SetPositionTo(x, y + change);
                TempMovementY -= change;
            }
        }

        ///
        //INTERPOLATE
        public void StartInterpolation(Vector2 start, Vector2 end, double time)
        {
            if (time <= 0)
            {
                interpolateVelocity = Vector2.Zero;
                interpolate = false;
                return;
            }

            Narrator.Log("New interpolation START ");
            currentInterpolateTime = 0.0f;
            interpolateTime = time;
            interpolateVelocity = (end - start) / (float)time;
            interpolateEndPos = end;
            interpolate = true;
        }

        public Rectangle GetValidInvalidateRect()
        {
            Rectangle validInvalidate = new Rectangle(this.rect.X, this.rect.Y + 10, this.rect.Width, this.rect.Height + 30);
            return validInvalidate;
        }

        protected virtual void Interpolate(Vector2 vel, double deltaTime)
        {
            Narrator.Log("Interpolating with: " +
                "Delta time: " + deltaTime + "\n" + 
                "Velocity: x: " + vel.X + " y: " + vel.Y + "\n");
            /*float dist = Vector2.Distance(new Vector2(this.rect.X, this.rect.Y), interpolateEndPos);
            if (dist < 5f)
            {
                StopInterpolation();
                return;
            }*/
            Debug.WriteLine("working=");
            DirtyRegionHandler.InvalidateRectangle(this.GetValidInvalidateRect());
            DisplaceX(vel.X * deltaTime);
            DisplaceY(vel.Y * deltaTime);

            currentInterpolateTime += deltaTime;
            if (interpolateTime <= currentInterpolateTime)
            {
                StopInterpolation();
                return;
            }
        }

        public void StopInterpolation()
        {
            this.interpolate = false;
            interpolateVelocity = Vector2.Zero;
        }


        private Image ResizeImage(Image img, int width, int height)
        {
            //Debug.WriteLine(width + " " + height);
            Bitmap bmp = new Bitmap(width, height);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.DrawImage(img, 0, 0, width, height);
            }
            return bmp;
        }
    }

    public class GameObjectData
    {
        [JsonProperty("Name")]
        public string Name;
        [JsonProperty("Width")]
        public int Width;
        [JsonProperty("Height")]
        public int Height;
        [JsonProperty("Animations")]
        public Dictionary<string, List<string>> Animations;
        [JsonProperty("AnimationSpeeds")]
        public Dictionary<string, int> AnimationSpeeds;
    }
}
