using UnityEngine;

[System.Serializable]
public class HotbarSlotData
{
    public ItemData item;
    public int amount;

    public bool IsEmpty()
    {
        return item == null || amount <= 0;
    }

    public void Clear()
    {
        item = null;
        amount = 0;
    }
}

public class HotbarData : MonoBehaviour
{
    public HotbarSlotData[] slots = new HotbarSlotData[9];

    void Awake()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null)
                slots[i] = new HotbarSlotData();
        }
    }

    public HotbarSlotData GetSlot(int index)
    {
        if (index < 0 || index >= slots.Length)
            return null;

        return slots[index];
    }

    public void SetSlot(int index, ItemData item, int amount)
    {
        if (index < 0 || index >= slots.Length)
            return;

        slots[index].item = item;
        slots[index].amount = amount;
    }

    public int AddItemToSlot(
    int slotIndex,
    ItemData item,
    int amount)
    {
        if (item == null || amount <= 0)
            return 0;

        HotbarSlotData slot = GetSlot(slotIndex);

        if (slot == null)
            return 0;

        if (!slot.IsEmpty() && slot.item != item)
            return 0;

        int currentAmount =
            slot.IsEmpty() ? 0 : slot.amount;

        int availableSpace =
            Mathf.Max(0, item.maxStackSize - currentAmount);

        int addedAmount =
            Mathf.Min(amount, availableSpace);

        if (addedAmount <= 0)
            return 0;

        slot.item = item;
        slot.amount = currentAmount + addedAmount;

        return addedAmount;
    }

    public void ClearSlot(int index)
    {
        if (index < 0 || index >= slots.Length)
            return;

        slots[index].Clear();
    }
}