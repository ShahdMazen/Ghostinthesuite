using UnityEngine;

public enum ItemCategory
{
    Resource,
    Keycard,
    Clue,
    MissionData,
    Consumable
}


[CreateAssetMenu(
    fileName = "NewItem",
    menuName = "Ghost In The Suite/Item Definition"
)]
public class ItemDefinition : ScriptableObject
{
    [Header("Item Details")]
    [SerializeField] private string itemId;
    [SerializeField] private string displayName;
    [SerializeField] private ItemCategory category;
    [TextArea]
    [SerializeField] private string description;
    [SerializeField] private Sprite icon;

    [Header("Gameplay")]
    [Min(0)]
    [SerializeField] private int scoreValue;

    public string ItemId => itemId;
    public string DisplayName => displayName;
    public ItemCategory Category => category;
    public string Description => description;
    public Sprite Icon => icon;
    public int ScoreValue => scoreValue;
}