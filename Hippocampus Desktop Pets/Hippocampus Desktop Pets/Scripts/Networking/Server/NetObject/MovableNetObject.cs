using Hippocampus_Desktop_Pets.Scripts.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Server.NetObject
{
    public class MovableNetObject : NetObject
    {
        public double VelocityX = 0; //Pixels per second I guess
        public double VelocityY = 0;
        public double TempMovementX = 0;
        public double TempMovementY = 0;

        protected bool moving = false;

        public virtual void Move(double delta)
        {

        }

        public void SetPosition(Vector2 newPosition)
        {
            this.x = (int)newPosition.X;
            this.y = (int)newPosition.Y;
        }

        public bool IsMoving() { return moving;  }

        public void StopMovement()
        {
            VelocityX = 0;
            VelocityY = 0;
            moving = false;
            TempMovementX = 0;
            TempMovementY = 0;
        }
    }
}
