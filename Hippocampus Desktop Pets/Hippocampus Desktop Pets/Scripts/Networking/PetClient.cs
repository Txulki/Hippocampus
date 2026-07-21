using Hippocampus_Desktop_Pets.Scripts.Core;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
using Hippocampus_Desktop_Pets.Scripts.Objects.Pet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking
{
    public class PetClient
    {
        //Owned pet:
        private PetObject pet;


        //Id and log of last received msessages from this client.
        public int id { get; set; }
        public PacketData[] typesTimesLog { get; set; }


        public PetClient(int id, PetObject ownedPet)
        {
            this.id = id;
            this.pet = ownedPet;
            ownedPet.SetPetClient(this);

            typesTimesLog = GeneralFunctions.InitializePacketArrayPerType();
        }

        public PetClient(int id)
        {
            this.id = id;
            typesTimesLog = GeneralFunctions.InitializePacketArrayPerType();
        }

        public PetClient(PetObject ownedPet) //Self 
        {
            this.id = 0;
            this.pet = ownedPet;
            ownedPet.SetPetClient(this);

            typesTimesLog = GeneralFunctions.InitializePacketArrayPerType();
        }

        public void CreatePet(string name, string petType)
        {
            this.pet = new PetObject(petType, name, 500, 0);
            pet.SetOwner(this);
            GameCore.toAddObjects.Add(pet);
        }
        public bool HasPet()
        {
            return pet != null;
        }

        public PetObject getPet()
        {
            return pet;
        }

    }
}
