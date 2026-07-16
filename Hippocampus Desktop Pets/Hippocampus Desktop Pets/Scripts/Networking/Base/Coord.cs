using Hippocampus_Desktop_Pets.Scripts.Core;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Base
{
    public struct LocalCoord
    {
        public int X;
        public int Y;

        public LocalCoord(int x, int y)
        {
            this.X = x;
            this.Y = y;
            Debug.WriteLine("x: " + x + " y: " + y);
        }

        //Convert to string, Server probably wants world positions though!
        public override readonly string ToString()
        {
            return $"{X}^{Y}";
        }

        //Operations for LocalCoord
        public static LocalCoord operator +(LocalCoord a, LocalCoord b)
            => new(a.X + b.X, a.Y + b.Y);

        public static LocalCoord operator -(LocalCoord a, LocalCoord b)
            => new(a.X - b.X, a.Y - b.Y);

        //Operations with a WorldCoord
        public static LocalCoord operator +(LocalCoord a, WorldCoord b)
        {
            LocalCoord localB = b.ToLocal();
            return new LocalCoord(a.X + localB.X, a.Y + localB.Y);
        }

        public static LocalCoord operator -(LocalCoord a, WorldCoord b)
        {
            LocalCoord localB = b.ToLocal();
            return new LocalCoord(a.X - localB.X, a.Y - localB.Y);
        }

        public static LocalCoord Zero => new(0, 0);

        public WorldCoord ToWorld()
        {
            return new WorldCoord(
                (int)MathF.Round((X - GameCore.GameWorldWidthOffset) * GameCore.ScreenRatio) ,
                (int)MathF.Round(Y * GameCore.ScreenRatio));
        }

        //Point converters to local coord
        public static LocalCoord FromWorldPoint(Point worldP)
        {
            WorldCoord worldCoord = WorldCoord.FromWorldPoint(worldP);
            return worldCoord.ToLocal();
        }
        public static LocalCoord FromLocalPoint(Point localP)
        {
            return new LocalCoord(localP.X, localP.Y);
        }

        //Vector2 converters to local coord
        public static LocalCoord FromWorldVector2(Vector2 worldV2)
        {
            WorldCoord worldCoord = WorldCoord.FromWorldVector2(worldV2);
            return worldCoord.ToLocal();
        }

        public static LocalCoord FromLocalVector2(Vector2 localV2)
        {
            LocalCoord localCoord = new LocalCoord((int)Math.Round(localV2.X), (int)Math.Round(localV2.Y));
            return localCoord;
        }


        public static bool operator ==(LocalCoord a, LocalCoord b)
            => a.X == b.X && a.Y == b.Y;

        public static bool operator !=(LocalCoord a, LocalCoord b)
            => !(a == b);

        public override bool Equals(object? obj)
        {
            return obj is LocalCoord other &&
                   X == other.X &&
                   Y == other.Y;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y);
        }
    }

    public struct WorldCoord
    {
        public int X;
        public int Y;

        public WorldCoord(int x, int y)
        {
            this.X = x;
            this.Y = y;
        }

        //Convert to string, recognized by server.
        public override readonly string ToString()
        {
            return $"{X}^{Y}";
        }

        public static WorldCoord operator +(WorldCoord a, WorldCoord b)
            => new(a.X + b.X, a.Y + b.Y);

        public static WorldCoord operator -(WorldCoord a, WorldCoord b)
            => new(a.X - b.X, a.Y - b.Y);

        public static WorldCoord operator +(WorldCoord a, LocalCoord b)
        {
            WorldCoord worldB = b.ToWorld();
            return new WorldCoord(a.X + worldB.X, a.Y + worldB.Y);
        }
        public static WorldCoord operator -(WorldCoord a, LocalCoord b)
        {
            WorldCoord worldB = b.ToWorld();
            return new WorldCoord(a.X - worldB.X, a.Y - worldB.Y);
        }

        public static WorldCoord Zero => new(0, 0);

        public LocalCoord ToLocal()
        {
            return new LocalCoord(
                (int)MathF.Round(X / GameCore.ScreenRatio),
                (int)MathF.Round(Y / GameCore.ScreenRatio));
        }

        //Point converters to world coord
        public static WorldCoord FromWorldPoint(Point worldP)
        {
            return new WorldCoord(worldP.X, worldP.Y);
        }

        public static WorldCoord FromLocalPoint(Point localP)
        {
            LocalCoord localCoord = LocalCoord.FromLocalPoint(localP);
            return localCoord.ToWorld();
        }

        //Vector2 converters to world coord
        public static WorldCoord FromWorldVector2(Vector2 worldV2)
        {
            WorldCoord worldCoord = new WorldCoord((int)Math.Round(worldV2.X), (int)Math.Round(worldV2.Y));
            return worldCoord;
        }
        public static WorldCoord FromLocalVector2(Vector2 localV2)
        {
            LocalCoord localCoord = LocalCoord.FromLocalVector2(localV2);
            return localCoord.ToWorld();
        }

        public static bool operator ==(WorldCoord a, WorldCoord b)
            => a.X == b.X && a.Y == b.Y;

        public static bool operator !=(WorldCoord a, WorldCoord b)
            => !(a == b);

        public override bool Equals(object? obj)
        {
            return obj is WorldCoord other &&
                   X == other.X &&
                   Y == other.Y;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y);
        }
    }
}
