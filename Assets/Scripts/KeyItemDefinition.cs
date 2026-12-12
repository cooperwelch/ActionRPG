using UnityEngine;

[CreateAssetMenu(fileName = "KeyItemDefinition", menuName = "ScriptableObjects/Items/Key Item Definition")]
public class KeyItemDefinition : ScriptableObject
{
    public string displayName;
    [TextArea]
    public string description;
    public Sprite icon;
}
