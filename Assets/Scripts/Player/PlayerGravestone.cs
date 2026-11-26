using System.Collections.Generic;
using UnityEngine;

public class PlayerGravestone : MonoBehaviour
{
    [Header("References")]
    public LootContainer lootContainer;

    private HotbarData hotbarData;
    private HotbarUI hotbarUI;

    private List<DeathInventoryEntry> storedItems =
        new List<DeathInventoryEntry>();

    private bool initialized;

    public void Initialize(
        List<DeathInventoryEntry> deathInventory,
        HotbarData playerHotbar,
        HotbarUI playerHotbarUI)
    {
        if (deathInventory == null || lootContainer == null)
        {
            Debug.LogError(
                "PlayerGravestone: Initialisierung fehlgeschlagen!"
            );

            return;
        }

        hotbarData = playerHotbar;
        hotbarUI = playerHotbarUI;

        storedItems.Clear();

        foreach (DeathInventoryEntry entry in deathInventory)
        {
            if (entry.item == null || entry.amount <= 0)
                continue;

            storedItems.Add(
                new DeathInventoryEntry(
                    entry.item,
                    entry.amount,
                    entry.originalSlotIndex,
                    entry.wasInHotbar
                )
            );
        }

        initialized = true;

        UpdateLootContainer();
    }

    public bool RestoreInventory(
        InventoryGridUI inventoryGrid)
    {
        if (!initialized || inventoryGrid == null)
            return false;

        foreach (DeathInventoryEntry entry in storedItems)
        {
            if (entry.amount <= 0)
                continue;

            int restoredAmount = 0;

            if (entry.wasInHotbar)
            {
                if (hotbarData != null)
                {
                    restoredAmount =
                        hotbarData.AddItemToSlot(
                            entry.originalSlotIndex,
                            entry.item,
                            entry.amount
                        );
                }
            }
            else
            {
                restoredAmount =
                    inventoryGrid.AddItemToSlot(
                        entry.originalSlotIndex,
                        entry.item,
                        entry.amount
                    );
            }

            entry.amount -= restoredAmount;
        }

        foreach (DeathInventoryEntry entry in storedItems)
        {
            if (entry.amount <= 0)
                continue;

            int restoredAmount =
                inventoryGrid.AddItem(
                    entry.item,
                    entry.amount
                );

            entry.amount -= restoredAmount;
        }

        storedItems.RemoveAll(
            entry => entry.amount <= 0
        );

        inventoryGrid.RefreshUI();

        if (hotbarUI != null)
        {
            hotbarUI.RefreshUI();
        }

        UpdateLootContainer();

        if (storedItems.Count == 0)
        {
            Destroy(gameObject);
            return true;
        }

        return false;
    }

    private void UpdateLootContainer()
    {
        if (lootContainer == null)
            return;

        lootContainer.loot.Clear();

        foreach (DeathInventoryEntry entry in storedItems)
        {
            if (entry.item == null || entry.amount <= 0)
                continue;

            LootEntry existingEntry =
                lootContainer.loot.Find(
                    loot => loot.item == entry.item
                );

            if (existingEntry != null)
            {
                existingEntry.amount += entry.amount;
            }
            else
            {
                lootContainer.loot.Add(
                    new LootEntry
                    {
                        item = entry.item,
                        amount = entry.amount
                    }
                );
            }
        }
    }
}