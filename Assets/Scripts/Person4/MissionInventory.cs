using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InventoryStack
{
    public ItemDefinition item;
    public int quantity;
}

public class MissionInventory : MonoBehaviour
{
    [SerializeField] private List<InventoryStack> items = new List<InventoryStack>();

    public IReadOnlyList<InventoryStack> Items => items;

    public void AddRewards(SearchReward[] rewards)
    {
        if (rewards == null)
            return;

        foreach (SearchReward reward in rewards)
        {
            if (reward != null && reward.item != null && reward.quantity > 0)
                AddItem(reward.item, reward.quantity);
        }
    }

    public void AddItem(ItemDefinition item, int quantity = 1)
    {
        if (item == null || quantity <= 0)
            return;

        foreach (InventoryStack stack in items)
        {
            if (stack.item != null && stack.item.ItemId == item.ItemId)
            {
                stack.quantity += quantity;
                Debug.Log($"Inventory: {stack.quantity} x {item.DisplayName}");
                return;
            }
        }

        items.Add(new InventoryStack
        {
            item = item,
            quantity = quantity
        });

        Debug.Log($"Inventory: added {quantity} x {item.DisplayName}");
    }

    public bool HasItem(ItemDefinition item)
    {
        if (item == null)
            return false;

        foreach (InventoryStack stack in items)
        {
            if (stack.item != null &&
                stack.item.ItemId == item.ItemId &&
                stack.quantity > 0)
            {
                return true;
            }
        }

        return false;
    }

    public int GetQuantity(ItemDefinition item)
    {
        if (item == null)
            return 0;

        foreach (InventoryStack stack in items)
        {
            if (stack.item != null && stack.item.ItemId == item.ItemId)
                return stack.quantity;
        }

        return 0;
    }

    public bool TryConsume(ItemDefinition item, int quantity = 1)
    {
    if (item == null || quantity <= 0)
        return false;

    for (int i = 0; i < items.Count; i++)
        {
        InventoryStack stack = items[i];

        if (stack.item == null || stack.item.ItemId != item.ItemId)
            continue;

        if (stack.quantity < quantity)
            return false;

        stack.quantity -= quantity;

        if (stack.quantity == 0)
            items.RemoveAt(i);

        Debug.Log($"Used {quantity} x {item.DisplayName}.");
        return true;
        }

    Debug.Log($"You don't have enough {item.DisplayName}.");
    return false;
    }
}