using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class BundleOffer
{
    public BundleDefinition definition;
    public List<ItemDefinition> items = new List<ItemDefinition>();
}


public class BundleGenerator : MonoBehaviour
{
    [SerializeField] private MissionInventory inventory;
    [SerializeField] private BundleDefinition[] bundleTiers;

    private readonly List<BundleOffer> offers = new List<BundleOffer>();
    private bool hasSelectedBundle;

    private void Start()
    {
        GenerateOffers();
    }

    private void GenerateOffers()
    {
        offers.Clear();

        foreach (BundleDefinition tier in bundleTiers)
        {
            if (tier == null)
                continue;

            List<ItemDefinition> pool = new List<ItemDefinition>();

            foreach (ItemDefinition item in tier.ItemPool)
            {
                if (item != null && !pool.Contains(item))
                    pool.Add(item);
            }

            Shuffle(pool);

            BundleOffer offer = new BundleOffer
            {
                definition = tier
            };

            int count = Mathf.Min(tier.ItemsToGrant, pool.Count);

            for (int i = 0; i < count; i++)
                offer.items.Add(pool[i]);

            offers.Add(offer);

            Debug.Log($"{tier.BundleName} bundle: {GetOfferContents(offer)}");
        }
    }

    private void Shuffle(List<ItemDefinition> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            (items[i], items[randomIndex]) = (items[randomIndex], items[i]);
        }
    }

    private string GetOfferContents(BundleOffer offer)
    {
        List<string> names = new List<string>();

        foreach (ItemDefinition item in offer.items)
            names.Add(item.DisplayName);

        return string.Join(", ", names);
    }

    public void SelectOffer(int index)
    {
        if (hasSelectedBundle)
        {
            Debug.Log("A bundle has already been selected.");
            return;
        }

        if (inventory == null || index < 0 || index >= offers.Count)
        {
            Debug.LogError("Bundle selection is not configured correctly.", this);
            return;
        }

        foreach (ItemDefinition item in offers[index].items)
            inventory.AddItem(item);

        hasSelectedBundle = true;
        Debug.Log($"Selected the {offers[index].definition.BundleName} bundle.");
    }

    [ContextMenu("Test: Select Easy Bundle")]
    private void TestSelectEasy()
    {
        SelectOffer(0);
    }

    public int OfferCount => offers.Count;

    public string GetOfferSummary(int index)
    {
    if (index < 0 || index >= offers.Count)
        return "Bundle unavailable";

    BundleOffer offer = offers[index];
    List<string> itemNames = new List<string>();

    foreach (ItemDefinition item in offer.items)
    {
        if (item != null)
            itemNames.Add(item.DisplayName);
    }

    return $"{offer.definition.BundleName} Bundle\n" +
           $"{string.Join(", ", itemNames)}";
    }
}