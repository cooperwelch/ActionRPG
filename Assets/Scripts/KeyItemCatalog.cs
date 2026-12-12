using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "KeyItemCatalog", menuName = "ScriptableObjects/Items/Key Item Catalog")]
public class KeyItemCatalog : ScriptableObject
{
    public List<KeyItemDefinition> keyItems = new List<KeyItemDefinition>();

    private Dictionary<string, KeyItemDefinition> byName;

    private void OnEnable()
    {
        byName = null;
    }

    public bool TryGet(string itemName, out KeyItemDefinition item)
    {
        item = null;
        if (string.IsNullOrEmpty(itemName))
        {
            return false;
        }

        EnsureMap();
        return byName.TryGetValue(itemName, out item) && item != null;
    }

    public List<KeyItemDefinition> GetAcquiredInCatalogOrder(IReadOnlyList<string> acquiredIds)
    {
        List<KeyItemDefinition> acquired = new List<KeyItemDefinition>();
        if (keyItems == null || acquiredIds == null || acquiredIds.Count == 0)
        {
            return acquired;
        }

        for (int i = 0; i < keyItems.Count; i++)
        {
            KeyItemDefinition item = keyItems[i];
            if (item == null)
            {
                continue;
            }

            if (ContainsId(acquiredIds, item.name))
            {
                acquired.Add(item);
            }
        }

        return acquired;
    }

    private static bool ContainsId(IReadOnlyList<string> acquiredIds, string itemName)
    {
        for (int i = 0; i < acquiredIds.Count; i++)
        {
            if (acquiredIds[i] == itemName)
            {
                return true;
            }
        }

        return false;
    }

    private void EnsureMap()
    {
        if (byName != null)
        {
            return;
        }

        byName = new Dictionary<string, KeyItemDefinition>();
        if (keyItems == null)
        {
            return;
        }

        for (int i = 0; i < keyItems.Count; i++)
        {
            KeyItemDefinition item = keyItems[i];
            if (item == null)
            {
                continue;
            }

            byName[item.name] = item;
        }
    }
}
