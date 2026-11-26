using System.Collections.Generic;
using UnityEngine;

public class InventoryGridUI : MonoBehaviour
{
    public static InventoryGridUI Instance;

    public GameObject slotPrefab;
    public Transform slotParent;
    public int slotCount = 20;

    public bool HasItem(ItemData item, int amount)
    {
        int total = 0;

        for (int i = 0; i < slotData.Count; i++)
        {
            if (!slotData[i].IsEmpty() && slotData[i].item == item)
                total += slotData[i].amount;
        }

        return total >= amount;
    }


    private bool slotsCreated = false;

    private List<InventorySlotUI> slotUIs = new List<InventorySlotUI>();
    private List<InventorySlotData> slotData = new List<InventorySlotData>();

    void Awake()
    {
  
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning(
                    $"Zweite InventoryGridUI gefunden! " +
                    $"Alt: {Instance.name}, Neu: {name}",
                    this
                );
            }

            Instance = this;
            CreateSlots();
    }

    void CreateSlots()
    {
        if (slotsCreated)
            return;

        slotsCreated = true;

        slotUIs.Clear();
        slotData.Clear();

        for (int i = 0; i < slotCount; i++)
        {
            InventorySlotData data = new InventorySlotData();
            slotData.Add(data);

            GameObject slotObject = Instantiate(slotPrefab, slotParent);
            InventorySlotUI slotUI = slotObject.GetComponent<InventorySlotUI>();

            slotUI.Setup(this, i);
            slotUI.ClearSlot();

            slotUIs.Add(slotUI);
        }
    }

    public int AddItem(ItemData item, int amount)
    {
        CreateSlots();

        if (item == null || amount <= 0)
            return 0;

        int originalAmount = amount;

        for (int i = 0; i < slotData.Count; i++)
        {
            if (!slotData[i].IsEmpty()
                && slotData[i].item == item
                && slotData[i].amount < item.maxStackSize)
            {
                int space =
                    item.maxStackSize -
                    slotData[i].amount;

                int addAmount =
                    Mathf.Min(space, amount);

                slotData[i].amount += addAmount;
                amount -= addAmount;

                if (amount <= 0)
                {
                    RefreshUI();
                    return originalAmount;
                }
            }
        }

        for (int i = 0; i < slotData.Count; i++)
        {
            if (slotData[i].IsEmpty())
            {
                int addAmount =
                    Mathf.Min(
                        amount,
                        item.maxStackSize
                    );

                slotData[i].item = item;
                slotData[i].amount = addAmount;

                amount -= addAmount;

                if (amount <= 0)
                {
                    RefreshUI();
                    return originalAmount;
                }
            }
        }

        RefreshUI();

        return originalAmount - amount;
    }

    public int AddItemToSlot(
    int slotIndex,
    ItemData item,
    int amount)
    {
        if (item == null || amount <= 0)
            return 0;

        if (slotIndex < 0 || slotIndex >= slotData.Count)
            return 0;

        InventorySlotData slot = slotData[slotIndex];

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

        RefreshUI();

        return addedAmount;
    }

    public void SwapSlots(int fromIndex, int toIndex)
    {
        if (fromIndex == toIndex)
            return;

        InventorySlotData fromSlot = slotData[fromIndex];
        InventorySlotData toSlot = slotData[toIndex];

        if (fromSlot.IsEmpty())
            return;

        if (!toSlot.IsEmpty() && fromSlot.item == toSlot.item)
        {
            toSlot.amount += fromSlot.amount;
            fromSlot.Clear();

            RefreshUI();
            return;
        }

        InventorySlotData temp = slotData[fromIndex];
        slotData[fromIndex] = slotData[toIndex];
        slotData[toIndex] = temp;

        RefreshUI();
    }

    public void SplitStack(int index)
    {
        InventorySlotData sourceSlot = slotData[index];

        if (sourceSlot.IsEmpty())
            return;

        if (sourceSlot.amount <= 1)
            return;

        int emptyIndex = -1;

        for (int i = 0; i < slotData.Count; i++)
        {
            if (slotData[i].IsEmpty())
            {
                emptyIndex = i;
                break;
            }
        }

        if (emptyIndex == -1)
        {
            return;
        }

        int splitAmount = sourceSlot.amount / 2;
        sourceSlot.amount -= splitAmount;

        slotData[emptyIndex].item = sourceSlot.item;
        slotData[emptyIndex].amount = splitAmount;

        RefreshUI();
    }

    public void RemoveItem(ItemData item, int amount)
    {
        int remaining = amount;

        for (int i = 0; i < slotData.Count; i++)
        {
            if (slotData[i].IsEmpty() || slotData[i].item != item)
                continue;

            int removeAmount = Mathf.Min(slotData[i].amount, remaining);

            slotData[i].amount -= removeAmount;
            remaining -= removeAmount;

            if (slotData[i].amount <= 0)
                slotData[i].Clear();

            if (remaining <= 0)
                break;
        }

        RefreshUI();
    }

    public void EatItem(int index)
    {
        if (index < 0 || index >= slotData.Count)
            return;

        InventorySlotData data = slotData[index];

        if (data.IsEmpty())
            return;

        if (data.item.itemType != ItemType.Food)
            return;

        PlayerStats playerStats = FindFirstObjectByType<PlayerStats>();

        if (playerStats == null)
        {
            return;
        }

        bool eaten = playerStats.EatFood(data.item);

        if (!eaten)
            return;

        data.amount--;

        if (data.amount <= 0)
        {
            data.Clear();
        }

        RefreshUI();
    }

    public void RefreshUI()
    {
        for (int i = 0; i < slotUIs.Count; i++)
        {
            if (slotData[i].IsEmpty())
                slotUIs[i].ClearSlot();
            else
                slotUIs[i].SetSlot(slotData[i].item, slotData[i].amount);
        }
    }
    public InventorySlotData GetSlotData(int index)
    {
        if (index < 0 || index >= slotData.Count)
            return null;

        return slotData[index];
    }

    public void MoveHotbarSlotToInventorySlot(InventoryHotbarSlotUI hotbarSlot, int inventoryIndex)
    {
        HotbarSlotData hotbarSlotData = hotbarSlot.hotbarData.GetSlot(hotbarSlot.slotIndex);

        if (hotbarSlotData == null || hotbarSlotData.IsEmpty())
            return;

        InventorySlotData targetSlot = slotData[inventoryIndex];

        if (targetSlot.IsEmpty())
        {
            targetSlot.item = hotbarSlotData.item;
            targetSlot.amount = hotbarSlotData.amount;

            hotbarSlot.hotbarData.ClearSlot(hotbarSlot.slotIndex);

            RefreshUI();
        }
    }
}