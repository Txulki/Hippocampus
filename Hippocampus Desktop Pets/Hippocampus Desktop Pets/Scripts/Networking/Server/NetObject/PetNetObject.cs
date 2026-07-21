using Hippocampus_Desktop_Pets.Scripts.Core;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Server.NetObject
{
    public class PetNetObject : MovableNetObject
    {
        private string name = "cat";
        private string anim = "Idle";

        public string PetType = string.Empty;

        private int width = 32;

        private bool flipped = false;
        private bool floored = false;
        private int mass = 5;
        private ServerClient dragger = null;

        public double SitChance = 0.5f;
        public double WalkChance = 0.4f;
        public double SleepChance = 0.1f;

        public void SetAnim(string anim) { this.anim = anim; }
        public string GetAnim() { return this.anim; }

        public int GetX() { return this.x; }
        public int GetY() { return this.y; }
        
        public bool IsFlipped() { return flipped; }
        public bool IsFloored() { return floored; }

        public Vector2 GetPosition() { return new Vector2(this.x, this.y); }

        //Petting
        private bool _petting = false;
        private double _pettingTimer = 0f;
        private const double END_PETTING_TIMER = 1f;

        public bool Petting { 
            get { return _petting; } 
            set { 
                _petting = value;
                PettingTimer = 0;
            } 
        }
        public double PettingTimer
        {
            get { return _pettingTimer; }
            set
            {
                _pettingTimer = value;
                if(_pettingTimer >= END_PETTING_TIMER)
                {
                    _pettingTimer = 0f;
                    Petting = false;
                }
            }
        }

        public PetNetObject(string name, string petType) : base()
        {
            this.name = name;
            this.PetType = petType;
        }

        public void SitIdle()
        {
            if (anim == "Idle") return;

            moving = false;
            this.SetAnim("Idle");
            this.StopMovement();
        }

        public void Sleep()
        {
            if (anim == "Sleep") return;
            moving = false;
            this.SetAnim("Sleep");
            this.StopMovement();
        }
        public void Walk(bool moveLeft)
        {
            if (anim == "Walk" && moveLeft == flipped) return;

            moving = true;
            this.SetAnim("Walk");

            if (moveLeft)
            {
                this.VelocityX = -32;
                flipped = true;
            }
            else
            {
                this.VelocityX = 32;
                flipped = false;
            }
        }

        public override void Move(double delta)
        {
            base.Move(delta);

            if (VelocityX > 0 && !canMoveRight())
            {
                Walk(true);
            }
            else if (VelocityX < 0f && !canMoveLeft())
            {
                Walk(false);
            }
            else
            {
                TempMovementX += (double)VelocityX * delta;
                if (MathF.Abs((float)TempMovementX) >= 1)
                {
                    int change = (int)TempMovementX / 1;
                    this.x = this.x + change;

                    TempMovementX -= change;
                }
            }
        }

        public void ApplyGravity(double delta, int floorHeight)
        {
            if (this.HasDragger()) return;
            
            if(((this.y + (this.width)) - floorHeight) > mass + 1)
            {
                this.y -= mass;
                floored = false;
            }
            else if((floorHeight - (this.y + this.width)) > mass + 1)
            {
                this.y += mass;
                floored = false;
            }
            else {
                this.y = floorHeight - this.width;
                floored = true;
            }
        }

        public bool canMoveRight()
        {
            if (this.x > GameCore.GAME_WORLD_WIDTH - this.width * 4) return false;
            else return true;
        }

        public bool canMoveLeft()
        {
            if (this.x < (this.width / 2) * 4) return false;
            else return true;
        }

        public string GetName() { return name; }


        public void SetDragger(ServerClient dragger)
        {
            this.dragger = dragger;
            this.SitIdle();
        }

        public ServerClient GetDragger() { return dragger; }
        public bool HasDragger() { return dragger != null;  }

        

    }
}
