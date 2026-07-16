using Hippocampus_Desktop_Pets.Scripts.Core;
using Hippocampus_Desktop_Pets.Scripts.Networking.Base;
using Hippocampus_Desktop_Pets.Scripts.Networking.Server.NetObject;
using System;
using System.Collections.Generic;
using System.Drawing.Text;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Networking.Server
{
    public static class ServerObjectBehaviour
    {
        public static ServerConnection server;

        private static readonly Random rand = new Random();
        private const double ChangeBehaviourRatePerSecond = 0.1f;

        public static int floorHeight = 30;

        public static void UpdatePetBehaviour(double deltaSinceLastPos)
        {
            MoveAllPets(deltaSinceLastPos);
            BehaveAllPets(deltaSinceLastPos);
        }

        private static void MoveAllPets(double deltaSinceLastPos)
        {
            foreach(ServerClient clData in server.connectedUsers)
            {
                PetNetObject pet = clData.pet;

                pet.ApplyGravity(deltaSinceLastPos, floorHeight);
                pet.Move(deltaSinceLastPos);
            }
        }

        private static void BehaveAllPets(double deltaSinceLastPos)
        {
            foreach (ServerClient clData in server.connectedUsers)
            {
                PetNetObject pet = clData.pet;
                if (pet.Petting) pet.PettingTimer += deltaSinceLastPos;

                if (pet.HasDragger() && !pet.IsFloored()) {
                    pet.SitIdle();
                    return;
                }

                if (!pet.IsFloored()) return;

                if (pet.x < 0) pet.Walk(false);
                else if (pet.x > GameCore.GAME_WORLD_WIDTH) pet.Walk(true);
                else
                {
                    double modifier = 1f;
                    if (pet.GetAnim() == "Sleep")
                    {
                        modifier *= 0.3f;
                    }
                    double changeBehaviourChance = ChangeBehaviourRatePerSecond * modifier * deltaSinceLastPos;
                    if (rand.NextDouble() < changeBehaviourChance)
                    {
                        Narrator.Log("Changing behaviour of " + pet.GetName());
                        double roll = rand.NextDouble();

                        if (roll < pet.SitChance)
                        {
                            pet.SitIdle();
                        }
                        else if (roll < pet.WalkChance + pet.SitChance)
                        {
                            int randFlip = rand.Next(0, 2);
                            if (randFlip == 0 && pet.canMoveLeft()) pet.Walk(true);
                            else if (randFlip == 0 && pet.canMoveRight()) pet.Walk(false);
                            else if (randFlip == 1 && pet.canMoveRight()) pet.Walk(false);
                            else if (randFlip == 1 && pet.canMoveLeft()) pet.Walk(true);
                            else pet.SitIdle();
                        }
                        else if (roll < pet.WalkChance + pet.SitChance + pet.SleepChance)
                        {
                            pet.Sleep();
                        }
                    }
                }
            }
        }
    }
}
