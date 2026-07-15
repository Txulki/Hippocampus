using Hippocampus_Desktop_Pets.Scripts.Core;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Objects
{
    public struct ParticleSettings
    {
        public double Lifetime;

        public (int Min, int Max) OffsetBoundsX;
        public (int Min, int Max) OffsetBoundsY;

        public (float Min, float Max) SpeedBounds;
        public (float Min, float Max) AngleBounds;
    }

    public class Particle : ClientSideObject
    {
        private double lifetime = 1.5;

        private Vector2 velocity;

        public Particle(string objectJson, int x, int y, ParticleSettings settings) : base(objectJson, x, y, GameObjectType.Particle)
        {
            this.lifetime = settings.Lifetime;

            x += GameCore.random.Next(
                settings.OffsetBoundsX.Min,
                settings.OffsetBoundsX.Max + 1);

            y += GameCore.random.Next(
                settings.OffsetBoundsY.Min,
                settings.OffsetBoundsY.Max + 1);

            LocalPosition = new LocalCoord(x, y);

            float angleDegrees = settings.AngleBounds.Min +
                (float)GameCore.random.NextDouble() *
                (settings.AngleBounds.Max - settings.AngleBounds.Min);

            float angle = angleDegrees * MathF.PI / 180f;
            float speed = settings.SpeedBounds.Min + (float)GameCore.random.NextDouble() * (settings.SpeedBounds.Max - settings.SpeedBounds.Min);

            velocity = new Vector2(
                MathF.Cos(angle),
                MathF.Sin(angle) * speed
                );
        }

        public override void MovementUpdate(double deltaTime)
        {
            lifetime -= deltaTime;

            if (lifetime <= 0)
            {
                GameCore.toRemoveObjects.Add(this);
            }

            base.MovementUpdate(deltaTime);
        }
    }
}
