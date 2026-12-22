using System.Collections.Generic;
using UnityEngine;


[DisallowMultipleComponent]
public sealed class PlayerState : MonoBehaviour
{
    [Header("Shared gameplay state")]
    public bool isHidden;
    public float noiseRadius;
    public bool isCaught;

    [Header("Inventory")]
    public List<string> inventory = new List<string>();

    public bool HasItem(string itemId)
    {
        return !string.IsNullOrWhiteSpace(itemId) && inventory.Contains(itemId);
    }

    public void AddItem(string itemId)
    {
        if (!string.IsNullOrWhiteSpace(itemId) && !inventory.Contains(itemId))
        {
            inventory.Add(itemId);
        }
    }

    public bool RemoveItem(string itemId)
    {
        return !string.IsNullOrWhiteSpace(itemId) && inventory.Remove(itemId);
    }
}

