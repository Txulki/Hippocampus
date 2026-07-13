using Hippocampus_Desktop_Pets.Scripts.Core;
using Hippocampus_Desktop_Pets.Scripts.Networking;
using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Objects.Pet
{
    public class PetObject : AuthoritativeObject
    {
        private PetClient? owner;
        protected string name;

        private int speed = 30;

        private PetClient controlledBy = null;
        public PetClient Dragger { get { return controlledBy; } }


        public PetObject(string objectJson, string name, int x, int y) : base(objectJson, x, y, GameObjectType.Pet)
        {
            this.name = name;
        }

        public override void SpecialRender()
        {
            base.SpecialRender();
        }

        public string GetName() { return name; }
        public int GetOwnerId() { return owner.id; }
        public string GetAnim() { return currentAnimation; }
        public void SetAnim(string anim) { if(anim != currentAnimation) this.ChangeAnimTo(anim); }

        public bool IsBeingDragged(out PetClient draggedBy)
        {
            if (controlledBy != null)
            {
                draggedBy = controlledBy;
                return true;
            }
            else
            {
                draggedBy = null;
                return false;
            }
        }

        protected override void Interpolate(Vector2 vel, double deltaTime)
        {
            base.Interpolate(vel, deltaTime);
            DirtyRegionHandler.InvalidateRectangle(this.GetValidInvalidateRect());
        }
        public bool IsBeingDraggedByClient(PetClient check)
        {
            return controlledBy == check;
        }

        public void SetDragger(PetClient dragger)
        {
            this.controlledBy = dragger;
        }

        public void SetDragger(int draggerId)
        {
            (bool found, PetClient client) = ClientFunctions.GetClientFromID(draggerId);
            if (client == null) return;
            else this.controlledBy = client;
        }

        public void SetOwner(PetClient owner)
        {
            this.owner = owner;
        }
        
        public void SetPetClient(PetClient owner) {
            this.owner = owner;
        }

        public void Walk(bool left)
        {
            //this.VelocityX = speed;
            this.ChangeAnimTo("Walk");
        }

        public void DoNothing()
        {
            this.StopMovement();
            this.ChangeAnimTo("Idle");
        }
    }
}
