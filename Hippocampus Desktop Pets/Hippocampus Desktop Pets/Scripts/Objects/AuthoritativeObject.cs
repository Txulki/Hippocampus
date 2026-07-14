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
        private Vector2 interpolateEndPos = Vector2.Zero;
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

            Narrator.Log("New interpolation START ");
            currentInterpolateTime = 0.0f;
            interpolateTime = time;
            interpolateVelocity = (end - start) / (float)time;
            interpolateEndPos = end;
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
            Narrator.Log("Interpolating with: " +
                "Delta time: " + deltaTime + "\n" +
                "Velocity: x: " + vel.X + " y: " + vel.Y + "\n");
            /*float dist = Vector2.Distance(new Vector2(this.rect.X, this.rect.Y), interpolateEndPos);
            if (dist < 5f)
            {
                StopInterpolation();
                return;
            }*/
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


    }
}
