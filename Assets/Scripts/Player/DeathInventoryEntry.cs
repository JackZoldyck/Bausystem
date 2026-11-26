using System;
using UnityEngine;

[Serializable]
public class DeathInventoryEntry
{
    public ItemData item;
    public int amount;
    public int originalSlotIndex;
    public bool wasInHotbar;

    public DeathInventoryEntry(
        ItemData item,
        int amount,
        int originalSlotIndex,
        bool wasInHotbar)
    {
        this.item = item;
        this.amount = amount;
        this.originalSlotIndex = originalSlotIndex;
        this.wasInHotbar = wasInHotbar;
    }
}