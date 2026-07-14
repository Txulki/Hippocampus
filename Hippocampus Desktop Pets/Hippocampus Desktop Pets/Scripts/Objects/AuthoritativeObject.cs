using Hippocampus_Desktop_Pets.Scripts.Core;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Objects
{
    public enum DragType
    {
        None = 0,
        Self = 1,
        Other = 2
    }
    public class AuthoritativeObject : GameObject
    {
        public DateTime currentAuthoritativePack = DateTime.MinValue;
        public (int, int) currentAuthoritativePos = (0, 0);
        public bool currentAuthoritativeFlip = false;

        public DateTime oldPosPack = DateTime.MinValue;
        public (int, int) oldPos = (0, 0);
        public bool oldFlippedState = false;
        public DragType LastDrag = DragType.None;

        private Vector2 interpolateVelocity = Vector2.Zero;
        private bool interpolate = false;

        //Interpolate starting and end positions for current interpolation:
        private Vector2 interpolateStart = Vector2.Zero;
        private Vector2 interpolateEnd = Vector2.Zero;

        private double interpolateTime = 0.0f;

        private double currentInterpolateTime;

        public AuthoritativeObject(string objectJson, int x, int y, GameObjectType type) : this(objectJson, x, y)
        {
            this.type = type;
        }

        public AuthoritativeObject(string objectJson, int x, int y) : base(objectJson, x, y)
        {
            currentAuthoritativePos = (x, y);
            oldPos = (x, y);
        }

        public override void MovementUpdate(double deltaTime)
        {
            if (this.interpolate)
            {
                Interpolate(this.interpolateVelocity, deltaTime);
            }
        }


        ///
        //INTERPOLATE
        //Start interpolation
        public void StartInterpolation(Vector2 start, Vector2 end, double time)
        {
            if (time <= 0)
            {
                interpolateVelocity = Vector2.Zero;
                interpolate = false;
                return;
            }

            time = 0.10f;
            Narrator.Log("New interpolation START ");
            currentInterpolateTime = 0.0f;
            interpolateTime = time;
            interpolateVelocity = (end - start) / (float)time;

            interpolateStart = start;
            interpolateEnd = end;
            interpolate = true;
        }

        //Stop interpolation
        public void StopInterpolation()
        {
            this.interpolate = false;
            interpolateVelocity = Vector2.Zero;
        }

        protected virtual void Interpolate(Vector2 vel, double deltaTime)
        {
            double remaining = interpolateTime - currentInterpolateTime;

            double step = Math.Min(deltaTime, remaining);

            DirtyRegionHandler.InvalidateRectangle(this.GetValidInvalidateRect());
            DisplaceX(vel.X * step);
            DisplaceY(vel.Y * step);

            currentInterpolateTime += step;

            if (currentInterpolateTime >= interpolateTime)
            {
                SetPositionTo((int)interpolateEnd.X,
                              (int)interpolateEnd.Y);

                StopInterpolation();
            }
        }


    }
}
