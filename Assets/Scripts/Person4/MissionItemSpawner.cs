using System.Collections.Generic;
using UnityEngine;


public class MissionItemSpawner : MonoBehaviour
{
    [SerializeField] private SearchableSpot[] possibleSpots;
    [SerializeField] private ItemDefinition keycard;
    [SerializeField] private ItemDefinition clue;

    private void Start()
    {
        List<SearchableSpot> uniqueSpots = new List<SearchableSpot>();

        foreach (SearchableSpot spot in possibleSpots)
        {
            if (spot != null && !uniqueSpots.Contains(spot))
                uniqueSpots.Add(spot);
        }

        if (uniqueSpots.Count < 2)
        {
            Debug.LogError("MissionItemSpawner needs at least two different searchable spots.", this);
            return;
        }

        if (keycard == null || clue == null)
        {
            Debug.LogError("Assign both a keycard and a clue item.", this);
            return;
        }

        int keycardIndex = Random.Range(0, uniqueSpots.Count);
        int clueIndex = Random.Range(0, uniqueSpots.Count - 1);

        if (clueIndex >= keycardIndex)
            clueIndex++;

        uniqueSpots[keycardIndex].AddMissionReward(keycard);
        uniqueSpots[clueIndex].AddMissionReward(clue);

        Debug.Log($"Keycard placed at {uniqueSpots[keycardIndex].SpotName}.");
        Debug.Log($"Clue placed at {uniqueSpots[clueIndex].SpotName}.");
    }
}