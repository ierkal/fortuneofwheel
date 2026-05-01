using System;
using NUnit.Framework;
using Game.Domain.Inventories;
using Game.Domain.Rewards;

namespace Game.Tests.EditMode
{
    public class InventoryTests
    {
        [Test]
        public void NewInventory_HasNoEntries()
        {
            Inventory inventory = new Inventory();

            Assert.AreEqual(0, inventory.Entries.Count);
        }

        [Test]
        public void Add_NewItem_StoresAmount()
        {
            Inventory inventory = new Inventory();
            RewardId grenade = new RewardId("m4_grenade");

            inventory.Add(grenade, 3);

            Assert.AreEqual(3, inventory.GetCount(grenade));
            Assert.AreEqual(1, inventory.Entries.Count);
        }

        [Test]
        public void Add_ExistingItem_AccumulatesAmount()
        {
            Inventory inventory = new Inventory();
            RewardId grenade = new RewardId("m4_grenade");

            inventory.Add(grenade, 3);
            inventory.Add(grenade, 5);
            inventory.Add(grenade, 1);

            Assert.AreEqual(9, inventory.GetCount(grenade));
            Assert.AreEqual(1, inventory.Entries.Count);
        }

        [Test]
        public void Add_DifferentItems_AreStoredSeparately()
        {
            Inventory inventory = new Inventory();
            RewardId grenade = new RewardId("m4_grenade");
            RewardId knife = new RewardId("knife");

            inventory.Add(grenade, 2);
            inventory.Add(knife, 4);

            Assert.AreEqual(2, inventory.GetCount(grenade));
            Assert.AreEqual(4, inventory.GetCount(knife));
            Assert.AreEqual(2, inventory.Entries.Count);
        }

        [Test]
        public void Add_RewardOverload_DelegatesCorrectly()
        {
            Inventory inventory = new Inventory();
            Reward reward = new Reward(new RewardId("knife"), 7);

            inventory.Add(reward);

            Assert.AreEqual(7, inventory.GetCount(reward.Id));
        }

        [Test]
        public void Add_WithZeroAmount_DoesNotCreateEntry()
        {
            Inventory inventory = new Inventory();
            RewardId bomb = new RewardId("bomb");

            inventory.Add(bomb, 0);

            Assert.AreEqual(0, inventory.Entries.Count,
                "Adding zero must not create a 0-count entry.");
            Assert.AreEqual(0, inventory.GetCount(bomb));
        }

        [Test]
        public void Add_WithZeroAmount_DoesNotChangeExistingEntry()
        {
            Inventory inventory = new Inventory();
            RewardId grenade = new RewardId("m4_grenade");
            inventory.Add(grenade, 5);

            inventory.Add(grenade, 0);

            Assert.AreEqual(5, inventory.GetCount(grenade));
        }

        [Test]
        public void Add_WithNegativeAmount_ThrowsArgumentOutOfRangeException()
        {
            Inventory inventory = new Inventory();

            Assert.Throws<ArgumentOutOfRangeException>(
                () => inventory.Add(new RewardId("x"), -1));
        }

        [Test]
        public void GetCount_ForUnknownItem_ReturnsZero()
        {
            Inventory inventory = new Inventory();

            Assert.AreEqual(0, inventory.GetCount(new RewardId("never_added")));
        }

        [Test]
        public void Clear_RemovesAllEntries()
        {
            Inventory inventory = new Inventory();
            inventory.Add(new RewardId("a"), 1);
            inventory.Add(new RewardId("b"), 2);
            inventory.Add(new RewardId("c"), 3);

            inventory.Clear();

            Assert.AreEqual(0, inventory.Entries.Count);
        }

        [Test]
        public void Clear_OnEmptyInventory_DoesNotThrow()
        {
            Inventory inventory = new Inventory();
            Assert.DoesNotThrow(() => inventory.Clear());
        }

        [Test]
        public void Add_AfterClear_StartsFromZero()
        {
            Inventory inventory = new Inventory();
            RewardId grenade = new RewardId("m4_grenade");
            inventory.Add(grenade, 5);

            inventory.Clear();
            inventory.Add(grenade, 2);

            Assert.AreEqual(2, inventory.GetCount(grenade),
                "After Clear, the entry should not retain its previous count.");
        }
    }
}