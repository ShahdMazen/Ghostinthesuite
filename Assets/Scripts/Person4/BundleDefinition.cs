using UnityEngine;

[CreateAssetMenu(
    fileName = "NewBundle",
    menuName = "Ghost In The Suite/Bundle Definition"
)]
public class BundleDefinition : ScriptableObject
{
    [SerializeField] private string bundleName;
    [SerializeField] private string difficulty;
    [SerializeField] private ItemDefinition[] itemPool;
    [Min(1)]
    [SerializeField] private int itemsToGrant = 2;

    public string BundleName => bundleName;
    public string Difficulty => difficulty;
    public ItemDefinition[] ItemPool => itemPool;
    public int ItemsToGrant => itemsToGrant;
}