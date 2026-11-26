using System.Collections.Generic;
using UnityEngine;

public class PlayerDeathInventory : MonoBehaviour
{
    [Header("References")]
    public InventoryGridUI inventoryGrid;
    public HotbarData hotbarData;
    public HotbarUI hotbarUI;
    public PlayerTool playerTool;

    private List<LootEntry> pendingDeathLoot =
        new List<LootEntry>();

    private List<DeathInventoryEntry> pendingDeathInventory =
        new List<DeathInventoryEntry>();

    public void CollectDeathLoot()
    {
        pendingDeathLoot.Clear();
        pendingDeathInventory.Clear();

        if (inventoryGrid == null || hotbarData == null)
        {
            Debug.LogError(
                "PlayerDeathInventory: Inventar oder Hotbar fehlt!"
            );

            return;
        }

        for (int i = 0; i < inventoryGrid.slotCount; i++)
        {
            InventorySlotData slot =
                inventoryGrid.GetSlotData(i);

            if (slot == null || slot.IsEmpty())
                continue;

            pendingDeathInventory.Add(
                new DeathInventoryEntry(
                    slot.item,
                    slot.amount,
                    i,
                    false
                )
            );

            AddLoot(slot.item, slot.amount);

            slot.Clear();
        }

        for (int i = 0; i < hotbarData.slots.Length; i++)
        {
            HotbarSlotData slot =
                hotbarData.GetSlot(i);

            if (slot == null || slot.IsEmpty())
                continue;

            pendingDeathInventory.Add(
                new DeathInventoryEntry(
                    slot.item,
                    slot.amount,
                    i,
                    true
                )
            );

            AddLoot(slot.item, slot.amount);

            hotbarData.ClearSlot(i);
        }

        inventoryGrid.RefreshUI();

        if (hotbarUI != null)
        {
            hotbarUI.DeselectAll();
            hotbarUI.RefreshUI();
        }

        if (playerTool != null)
        {
            playerTool.RefreshEquipmentFromHotbar();
        }

        Debug.Log(
            $"DEATH INVENTORY: {pendingDeathLoot.Count} verschiedene Gegenstände in {pendingDeathInventory.Count} Slots gesichert."
        );
    }

    private void AddLoot(ItemData item, int amount)
    {
        if (item == null || amount <= 0)
            return;

        foreach (LootEntry entry in pendingDeathLoot)
        {
            if (entry.item == item)
            {
                entry.amount += amount;
                return;
            }
        }

        pendingDeathLoot.Add(
            new LootEntry
            {
                item = item,
                amount = amount
            }
        );
    }

    public List<LootEntry> GetDeathLoot()
    {
        return new List<LootEntry>(
            pendingDeathLoot
        );
    }

    public List<DeathInventoryEntry> GetDeathInventory()
    {
        return new List<DeathInventoryEntry>(
            pendingDeathInventory
        );
    }

    public void ClearPendingLoot()
    {
        pendingDeathLoot.Clear();
        pendingDeathInventory.Clear();
    }
}
