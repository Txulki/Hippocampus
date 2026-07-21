using Hippocampus_Desktop_Pets.Scripts.Objects;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;

namespace Hippocampus_Desktop_Pets.Scripts.Core
{
    public class PetListing
    {
        [JsonProperty("Pets")]
        public List<string> Pets { get; set; } = new();
    }

    public class ObjectListing
    {
        [JsonProperty("GameObjects")]
        public List<string> GameObjects { get; set; } = new();
    }

    public static class FileHelper
    {
        private static readonly Dictionary<string, Image> imageCache = new();
        private static readonly Dictionary<string, GameObjectData> objectDataCache = new();
        private static readonly Dictionary<string, Image> flippedImageCache = new();

        private static readonly Dictionary<string, List<Image>> spritesheetCache = new();

        private static List<string> petListing = new();
        private static List<string> objectListing = new();

        //Return list with all available pets
        public static void LoadPetListing()
        {
            string path = GameCore.PET_LISTING_PATH;

            string json = File.ReadAllText(path);
            PetListing? listing = JsonConvert.DeserializeObject<PetListing>(json);
            petListing = listing?.Pets ?? new List<string>();
        }

        public static void LoadGameObjectListing()
        {
            string path = GameCore.OBJECT_LISTING_PATH;

            string json = File.ReadAllText(path);
            ObjectListing? listing = JsonConvert.DeserializeObject<ObjectListing>(json);
            objectListing = listing?.GameObjects ?? new List<string>();
        }

        //Obtain path of specific pet folder
        private static string GetPetFolderPath(string pet)
        {
            string petFolderPath = $"Pets/{pet}";
            return petFolderPath;
        }

        //Obtain path of specific object folder
        private static string GetObjFolderPath(string name)
        {
            string objFolderPath = $"Objects/{name}";
            return objFolderPath;
        }

        //Return true if pet is in pet listing.
        private static bool IsInPetListing(string pet)
        {
            return petListing.Contains(pet);
        }

        private static bool IsInObjectListing(string name)
        {
            return objectListing.Contains(name);
        }

        //Obtain the .json of the pet. Call with string from GetPetFolderPath(string pet).
        private static string GetPetJsonFromPetFolderPath(string folderPath)
        {
            string petJsonPath = $"{folderPath}/pet.json";
            string petJson = string.Empty;
            if(File.Exists(petJsonPath))
            {
                petJson = File.ReadAllText(petJsonPath);
            }
            return petJson;
        }

        private static string GetObjectJsonFromObjectFolderPath(string folderPath)
        {
            string objJsonPath = $"{folderPath}/obj.json";
            string objJson = string.Empty;
            if(File.Exists(objJsonPath))
            {
                objJson = File.ReadAllText(objJsonPath);
            }
            return objJson;
        }

        //Takes the pet name and looks for the pet folder and json, deserializes the object and returns it.
        public static GameObjectData GetPetObjectData(string pet)
        {
            string folderPath = GetPetFolderPath(pet);
            string jsonContent = GetPetJsonFromPetFolderPath(folderPath);

            GameObjectData? petData = JsonConvert.DeserializeObject<GameObjectData>(jsonContent);
            return petData != null ? (GameObjectData)petData : new GameObjectData();
        }

        public static GameObjectData GetObjectData(string name)
        {
            string objectPath = GetObjFolderPath(name);
            string objContent = GetObjectJsonFromObjectFolderPath(objectPath);

            GameObjectData? objData = JsonConvert.DeserializeObject<GameObjectData>(objContent);
            return objData != null ? (GameObjectData)objData : new GameObjectData();
        }

        public static Dictionary<string, List<Image>> LoadGameObjectAnimations(GameObjectData data, float petSizeModifier)
        {
            Dictionary<string, List<Image>> animations = new();
            foreach (var animation in data.Animations)
            {
                List<Image> animationFrames = new List<Image>();
                List<Image> flippedFrames = new List<Image>();

                foreach (var framePath in animation.Value)
                {
                    if (!imageCache.TryGetValue(framePath, out Image scaled))
                    {
                        using Image original = Image.FromFile($"Objects/{data.Name}/{framePath}.png");

                        scaled = ResizeImage(
                            original,
                            (int)(original.Width * petSizeModifier),
                            (int)(original.Height * petSizeModifier));

                        imageCache[framePath] = scaled;
                    }
                    animationFrames.Add(imageCache[framePath]);
                }

                animations.Add(animation.Key, animationFrames);
            }
            return animations;
        }

        public static Dictionary<string, List<Image>> LoadPetAnimations(GameObjectData petData, float petSizeModifier)
        {
            Dictionary<string, List<Image>> animations = new();
            foreach (var animation in petData.Animations)
            {
                foreach (var animationSheet in animation.Value)
                {
                    if (!spritesheetCache.TryGetValue(animationSheet, out List<Image> sprites))
                    {
                        List<Image> animationFrames = new List<Image>();

                        using Bitmap sheet = new Bitmap($"Pets/{petData.Name}/{animationSheet}.png");
                        int frameWidth = petData.Width;

                        for(int x = 0; x < sheet.Width; x += frameWidth)
                        {
                            Bitmap frame = sheet.Clone(
                                new Rectangle(x, 0, frameWidth, frameWidth),
                                sheet.PixelFormat);

                            Image resizedFrame = ResizeImage(
                            frame,
                            (int)(frame.Width * petSizeModifier),
                            (int)(frame.Height * petSizeModifier));

                            animationFrames.Add(resizedFrame);
                        }
                        spritesheetCache[animationSheet] = animationFrames;
                        animations.Add(animation.Key, animationFrames);
                    }
                    else
                    {
                        animations.Add(animation.Key, sprites);
                    }
                }

                
            }
            return animations;
        }

        public static Dictionary<string, List<Image>> GetFlippedAnimations(Dictionary<string, List<Image>> anims)
        {
            var flippedAnims = new Dictionary<string, List<Image>>();

            foreach (var animation in anims)
            {
                var flippedFrames = new List<Image>();

                foreach (var image in animation.Value)
                {
                    Bitmap flipped = new Bitmap(image);
                    flipped.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    flippedFrames.Add(flipped);
                }

                flippedAnims[animation.Key] = flippedFrames;
            }

            return flippedAnims;
        }

        public static Dictionary<string, int> LoadGameObjectAnimSpeeds(GameObjectData data)
        {
            Dictionary<string, int> animSpeeds = new();
            foreach (string anim in data.Animations.Keys)
            {
                int speed = 0;
                data.AnimationSpeeds.TryGetValue(anim, out speed);
                animSpeeds.Add(anim, speed);
            }
            return animSpeeds;
        }

        private static Image ResizeImage(Image img, int width, int height)
        {
            Bitmap bmp = new Bitmap(width, height);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.DrawImage(img, 0, 0, width, height);
            }
            return bmp;
        }
    }
}