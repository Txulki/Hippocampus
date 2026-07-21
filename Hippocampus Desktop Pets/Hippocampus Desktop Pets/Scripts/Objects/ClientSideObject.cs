using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Objects
{
    public class ClientSideObject : GameObject
    {
        public ClientSideObject(string objectJson, int x, int y, GameObjectType type) : base(objectJson, x, y, type)
        {

        }
    }
}
