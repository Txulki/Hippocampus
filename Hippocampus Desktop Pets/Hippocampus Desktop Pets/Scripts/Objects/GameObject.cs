using Hippocampus_Desktop_Pets.Scripts.Core;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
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
        Pet = 1,
        Particle = 2,
    }

    public class GameObject
    {
        public Image sprite;
        public Rectangle rect;

        protected GameObjectType type = GameObjectType.Default;

        public Dictionary<string, List<Image>> animations;
        public Dictionary<string, List<Image>> animationsFlipped;
        public Dictionary<string, int> animationSpeeds;

        private static readonly Dictionary<string, GameObjectData> objectDataCache = new();
        private static readonly Dictionary<string, Image> imageCache = new();
        private static readonly Dictionary<string, Image> flippedImageCache = new();

        //Position:
        private int _x;
        private int _y;
        private int x { get { return _x; } set { _x = value; Center.X = (value + (int)Math.Round((double)rect.Width / 2f)); } }
        private int y { get { return _y; } set { _y = value; Center.Y = (value + (int)Math.Round((double)rect.Height / 2f)); } }

        //Rect center
        public LocalCoord Center = new LocalCoord(0, 0);
        
        public int PetSizeModifier { get { return (int)Math.Round(GameCore.ObjectScaleModifier * 4); } }
        public LocalCoord LocalPosition
        {
            get { return new LocalCoord(x, y); }
            set {
                x = value.X;
                y = value.Y;
                this.rect.X = value.X;

                int petBottomY = Screen.PrimaryScreen.Bounds.Height - (Screen.PrimaryScreen.Bounds.Height - GameCore.PetFloor) - value.Y;
                int petTopY = petBottomY - height * PetSizeModifier; //Screen ratio to be used.
                this.rect.Y = petTopY;
            } 
        }
        public WorldCoord WorldPosition
        {
            get { return new LocalCoord(x, y).ToWorld(); }
            set {
                LocalCoord local = value.ToLocal();
                LocalPosition = local;
            }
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
        
        //IsAnimated
        private bool animated = true;
        public bool Animated { get { return animated; } set { animated = value; } }

        public float amountToMove = 0;
        public bool flipped = false;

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
            Debug.WriteLine("GameObject creation started");
            try
            {
                if (!objectDataCache.TryGetValue(objectJson, out GameObjectData gameObjectData))
                {
                    string fileContent = File.ReadAllText($"Objects/{objectJson}.json");
                    gameObjectData = JsonConvert.DeserializeObject<GameObjectData>(fileContent);

                    objectDataCache[objectJson] = gameObjectData;
                }

                height = gameObjectData.Height;

                animated = gameObjectData.Animated;

                rect = new Rectangle()
                {
                    X = 0,
                    Y = 50,
                    Width = (int)(gameObjectData.Width * PetSizeModifier), //Screen ratio to be used?
                    Height = (int)(gameObjectData.Height * PetSizeModifier) //Screen ratio to be used?
                };
                LocalPosition = new LocalCoord(x, y);

                animations = new Dictionary<string, List<Image>>();
                animationsFlipped = new Dictionary<string, List<Image>>();

                foreach (var animation in gameObjectData.Animations)
                {
                    List<Image> animationFrames = new List<Image>();
                    List<Image> flippedFrames = new List<Image>();

                    foreach (var framePath in animation.Value)
                    {
                        if (!imageCache.TryGetValue(framePath, out Image scaled))
                        {
                            using Image original = Image.FromFile($"Assets/{framePath}.png");

                            scaled = ResizeImage(
                                original,
                                (int)(original.Width * PetSizeModifier),
                                (int)(original.Height * PetSizeModifier));

                            imageCache[framePath] = scaled;

                            Bitmap flipped = new Bitmap(scaled);
                            flipped.RotateFlip(RotateFlipType.RotateNoneFlipX);
                            flippedImageCache[framePath] = flipped;
                        }

                        animationFrames.Add(imageCache[framePath]);
                        flippedFrames.Add(flippedImageCache[framePath]);
                    }

                    animations.Add(animation.Key, animationFrames);
                    animationsFlipped.Add(animation.Key, flippedFrames);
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
                Debug.WriteLine("GameObject creation finished");
            }
            catch (Exception e)
            {
                Debug.WriteLine(e.ToString());
                Debug.WriteLine(height);
                Debug.WriteLine(rect);
            }
        }

        public virtual void SpecialRender()
        {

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

        public virtual void MovementUpdate(double deltaTime) {}

        protected void DisplaceX(double moveX)
        {
            TempMovementX += moveX;
            if (TempMovementX >= 1 || TempMovementX <= -1)
            {
                int change = (int)TempMovementX;
                LocalPosition += new LocalCoord(change, 0);
                TempMovementX -= change;
            }
        }
        protected void DisplaceY(double moveY)
        {
            TempMovementY += moveY;
            if (TempMovementY >= 1 || TempMovementY <= -1)
            {
                int change = (int)TempMovementY / 1;
                LocalPosition += new LocalCoord(0, change);
                TempMovementY -= change;
            }
        }


        public Rectangle GetValidInvalidateRect()
        {
            Rectangle validInvalidate = new Rectangle(this.rect.X, this.rect.Y + 10, this.rect.Width, this.rect.Height + 30);
            return validInvalidate;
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
        [JsonProperty("Animated")]
        public bool Animated;
        [JsonProperty("Animations")]
        public Dictionary<string, List<string>> Animations;
        [JsonProperty("AnimationSpeeds")]
        public Dictionary<string, int> AnimationSpeeds;
    }
}
