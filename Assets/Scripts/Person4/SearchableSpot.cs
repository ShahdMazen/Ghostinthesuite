using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SearchReward
{
    public ItemDefinition item;
    [Min(1)] public int quantity = 1;
}

public class SearchableSpot : MonoBehaviour
{
    [Header("Spot")]
    [SerializeField] private string spotId = "search_spot";
    [SerializeField] private string spotName = "Search spot";

    [Header("Rewards")]
    [SerializeField] private SearchReward[] contents;
    [SerializeField] private MissionInventory inventory;

    public string SpotId => spotId;
    public string SpotName => spotName;
    public bool IsSearched { get; private set; }

    public void AddMissionReward(ItemDefinition item, int quantity = 1)
    {
        if (item == null || quantity < 1)
            return;

        List<SearchReward> updatedContents = new List<SearchReward>(contents);

        foreach (SearchReward reward in updatedContents)
        {
            if (reward.item == item)
            {
                reward.quantity += quantity;
                contents = updatedContents.ToArray();
                return;
            }
        }

        updatedContents.Add(new SearchReward
        {
            item = item,
            quantity = quantity
        });

        contents = updatedContents.ToArray();
    }

    public SearchReward[] CompleteSearch()
    {
        if (IsSearched)
        {
            Debug.Log($"{spotName} has already been searched.", this);
            return Array.Empty<SearchReward>();
        }

        if (inventory == null)
        {
            Debug.LogError($"Assign a MissionInventory to {spotName}.", this);
            return Array.Empty<SearchReward>();
        }

        IsSearched = true;
        inventory.AddRewards(contents);

        Debug.Log($"Search complete: {spotName}.", this);
        return contents;
    }

    [ContextMenu("Test: Complete Search")]
    private void TestCompleteSearch()
    {
        CompleteSearch();
    }
}