using BepInEx;
using RoR2;
using RoR2.ExpansionManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace TimedSeeSChest
{
    // Metadata
    [BepInPlugin("Samuel17.Timed_SeeS_Chest", "Timed_SeeS_Chest", "1.0.1")]

    public class Main : BaseUnityPlugin
    {
        // Config fields
        public static string itemString = "EquipmentMagazine";
        public static int itemCount = 5;

        public void Awake()
        {
            // Logging!
            Log.Init(Logger);

            // Configs
            itemString = Config.Bind("Rewards", "Item Type", "EquipmentMagazine", "Specify the item dropped by the Timed Security Chest by entering its internal name.\nAlso accepts RandomWhite, RandomGreen and RandomRed as values.").Value;
            itemCount = Config.Bind("Rewards", "Item Count", 5, "The amount of items dropped by the Timed Security Chest.").Value;

            // Main hook
            On.EntityStates.TimedChest.Opening.OnEnter += OpenChest;
        }

        // Opening the Timed Security Chest
        private void OpenChest(On.EntityStates.TimedChest.Opening.orig_OnEnter orig, EntityStates.TimedChest.Opening self)
        {
            orig(self);
            if (NetworkServer.active)
            {
                Vector3 origin = self.transform.position + Vector3.up * 1.5f;    
                Vector3 baseVelocity = Vector3.up * 24f + Vector3.forward * 4f;
                float baseYRotation = self.transform.eulerAngles.y;

                float angle;
                switch (itemCount)
                {
                    case 1:
                        angle = 0;
                        break;
                    case 2:
                        angle = -30;
                        break;
                    case 3:
                        angle = -45;
                        break;
                    default:
                        angle = -60;
                        break;
                };

                for (int i = 0; i < itemCount; i++)
                {
                    PickupIndex pickupIndex = ChooseItem();
                    if (pickupIndex != PickupIndex.none)
                    {
                        Vector3 velocity = Quaternion.AngleAxis(baseYRotation + angle, Vector3.up) * baseVelocity;
                        PickupDropletController.CreatePickupDroplet(new UniquePickup(pickupIndex), origin, velocity, false, false);

                        // Increment the angle
                        switch (itemCount)
                        {
                            case 2:
                                angle += 60;
                                break;
                            case 3:
                                angle += 45;
                                break;
                            default:
                                angle += 120 / (itemCount - 1);
                                break;
                        };
                    }
                }
            }
        }

        // Choose the item
        private PickupIndex ChooseItem()
        {
            PickupIndex pickup = PickupIndex.none;
            List<PickupIndex> list = null;
            Xoroshiro128Plus treasureRng = Run.instance.treasureRng;

            switch (itemString)
            {
                case "RandomWhite":
                    list = Run.instance.availableTier1DropList;
                    if (list.Count > 0) {
                        pickup = treasureRng.NextElementUniform(list);
                    }
                    break;

                case "RandomGreen":
                    list = Run.instance.availableTier2DropList;
                    if (list.Count > 0) {
                        pickup = treasureRng.NextElementUniform(list);
                    }
                    break;

                case "RandomRed":
                    list = Run.instance.availableTier3DropList;
                    if (list.Count > 0) {
                        pickup = treasureRng.NextElementUniform(list);
                    }
                    break;

                default:
                    ItemIndex itemIndex = ItemCatalog.FindItemIndex(itemString);

                    if (itemIndex == ItemIndex.None) {
                        break;
                    }

                    ItemDef itemDef = ItemCatalog.GetItemDef(itemIndex);
                    if (!itemDef) {
                        break;
                    }

                    // Check for proper DLC. If unavailable, substitute for a random item of the same tier. If void, substitute for the uncorrupted variant.
                    ExpansionDef expansionDef = itemDef.requiredExpansion;
                    if (itemDef.requiredExpansion && !Run.instance.IsExpansionEnabled(expansionDef))
                    {
                        switch (itemDef.tier)
                        {
                            case ItemTier.Tier1:
                                list = Run.instance.availableTier1DropList;
                                if (list.Count > 0)
                                {
                                    pickup = treasureRng.NextElementUniform(list);
                                }
                                break;

                            case ItemTier.Tier2:
                                list = Run.instance.availableTier2DropList;
                                if (list.Count > 0)
                                {
                                    pickup = treasureRng.NextElementUniform(list);
                                }
                                break;

                            case ItemTier.Tier3:
                                list = Run.instance.availableTier3DropList;
                                if (list.Count > 0)
                                {
                                    pickup = treasureRng.NextElementUniform(list);
                                }
                                break;

                            case ItemTier.Boss:
                                list = Run.instance.availableBossDropList;
                                if (list.Count > 0)
                                {
                                    pickup = treasureRng.NextElementUniform(list);
                                }
                                break;

                            case ItemTier.Lunar:
                                list = Run.instance.availableLunarItemDropList;
                                if (list.Count > 0)
                                {
                                    pickup = treasureRng.NextElementUniform(list);
                                }
                                break;

                            case ItemTier.VoidTier1:
                                pickup = SwapToUncorruptedVariant(itemDef, list, treasureRng);
                                break;

                            case ItemTier.VoidTier2:
                                pickup = SwapToUncorruptedVariant(itemDef, list, treasureRng);
                                break;

                            case ItemTier.VoidTier3:
                                pickup = SwapToUncorruptedVariant(itemDef, list, treasureRng);
                                break;

                            case ItemTier.VoidBoss:
                                list = Run.instance.availableBossDropList;
                                if (list.Count > 0)
                                {
                                    pickup = treasureRng.NextElementUniform(list);
                                }
                                break;

                            default:
                                break;
                        }
                    } else
                    {
                        pickup = PickupCatalog.FindPickupIndex("ItemIndex." + itemString);
                    }

                    break;
            }

            return pickup;
        }

        private PickupIndex SwapToUncorruptedVariant(ItemDef itemDef, List<PickupIndex> list, Xoroshiro128Plus treasureRng)
        {
            PickupIndex pickup = PickupIndex.none;

            ItemDef.Pair[] voidPairs = ItemCatalog.itemRelationships[DLC1Content.ItemRelationshipTypes.ContagiousItem];
            foreach (ItemDef.Pair pair in voidPairs)
            {
                if (pair.itemDef2 == itemDef)
                {
                    pickup = PickupCatalog.FindPickupIndex(pair.itemDef1.itemIndex);
                    itemDef = pair.itemDef1;

                    // Check for proper DLC. If unavailable, substitute for a random item of the same tier. If void, substitute for the uncorrupted variant.
                    ExpansionDef expansionDef = itemDef.requiredExpansion;
                    if (itemDef.requiredExpansion && !Run.instance.IsExpansionEnabled(expansionDef))
                    {
                        switch (itemDef.tier)
                        {
                            case ItemTier.Tier1:
                                list = Run.instance.availableTier1DropList;
                                if (list.Count > 0)
                                {
                                    pickup = treasureRng.NextElementUniform(list);
                                }
                                break;

                            case ItemTier.Tier2:
                                list = Run.instance.availableTier2DropList;
                                if (list.Count > 0)
                                {
                                    pickup = treasureRng.NextElementUniform(list);
                                }
                                break;

                            case ItemTier.Tier3:
                                list = Run.instance.availableTier3DropList;
                                if (list.Count > 0)
                                {
                                    pickup = treasureRng.NextElementUniform(list);
                                }
                                break;

                            case ItemTier.Boss:
                                list = Run.instance.availableBossDropList;
                                if (list.Count > 0)
                                {
                                    pickup = treasureRng.NextElementUniform(list);
                                }
                                break;

                            case ItemTier.Lunar:
                                list = Run.instance.availableLunarItemDropList;
                                if (list.Count > 0)
                                {
                                    pickup = treasureRng.NextElementUniform(list);
                                }
                                break;

                            default:
                                break;
                        }
                    }

                    break;
                }
            }

            return pickup;
        }
    }
}
