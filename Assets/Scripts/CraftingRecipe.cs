using System;
using System.Collections.Generic;
using UnityEngine;

public enum CraftRequirementType
{
    SecondaryWeaponAcquired,
    HasReinforcedArmor
}

[Serializable]
public class CraftRequirement
{
    public CraftRequirementType type;
    public SecondaryWeapon secondaryWeapon;
}

public enum CraftEffectType
{
    AddSecondaryWeaponAmmo,
    CraftReinforcedArmor,
    RepairReinforcedArmor
}

public enum CraftCurrencyType
{
    Ore,
    ObsidianOre
}

[CreateAssetMenu(fileName = "CraftingRecipe", menuName = "ScriptableObjects/Crafting/Crafting Recipe")]
public class CraftingRecipe : ScriptableObject
{
    public string displayName;
    public string lockedDisplayName;
    [TextArea]
    public string description;
    [TextArea]
    public string lockedDescription;
    public Sprite icon;
    public Sprite lockedIcon;
    public int hammerLevelRequired = 1;
    public CraftCurrencyType currencyType = CraftCurrencyType.Ore;
    public int oreCost;
    public int obsidianCost;
    [TextArea]
    public string unavailableMessage = "This recipe is unavailable.";
    [TextArea]
    public string unaffordableMessage = "Not enough ore.";
    [TextArea]
    public string unaffordableObsidianMessage = "Not enough obsidian ore.";
    [TextArea]
    public string maxAmmoMessage = "Already at max ammo.";
    [TextArea]
    public string armorFullyRepairedMessage = "Armor is already fully repaired.";
    public List<CraftRequirement> requirements = new List<CraftRequirement>();
    public CraftEffectType effectType = CraftEffectType.AddSecondaryWeaponAmmo;
    public SecondaryWeapon targetSecondaryWeapon;
    public int ammoAmount;

    public int DisplayCost => UsesObsidianCurrency ? obsidianCost : oreCost;

    public bool UsesObsidianCurrency =>
        currencyType == CraftCurrencyType.ObsidianOre
        || effectType == CraftEffectType.CraftReinforcedArmor
        || obsidianCost > 0;

    public bool MeetsRequirements()
    {
        foreach (CraftRequirement requirement in requirements)
        {
            if (!EvaluateRequirement(requirement))
            {
                return false;
            }
        }

        return true;
    }

    public bool CanAfford()
    {
        if (UsesObsidianCurrency)
        {
            return PlayerStats.ObsidianOre >= obsidianCost;
        }

        return PlayerStats.Ore >= oreCost;
    }

    public bool IsAtMaxAmmo()
    {
        if (effectType != CraftEffectType.AddSecondaryWeaponAmmo || targetSecondaryWeapon == null)
        {
            return false;
        }

        return PlayerStats.GetSecondaryWeaponAmmo(targetSecondaryWeapon.name) >= targetSecondaryWeapon.maxAmmo;
    }

    public bool IsArmorFullyRepaired()
    {
        if (effectType != CraftEffectType.RepairReinforcedArmor)
        {
            return false;
        }

        return PlayerStats.ArmorCapacity > 0 && PlayerStats.Armor >= PlayerStats.ArmorCapacity;
    }

    public bool CanCraft()
    {
        return MeetsRequirements() && CanAfford() && !IsAtMaxAmmo() && !IsArmorFullyRepaired();
    }

    public string GetDescription()
    {
        if (!MeetsRequirements())
        {
            return !string.IsNullOrEmpty(lockedDescription) ? lockedDescription : unavailableMessage;
        }

        return description ?? string.Empty;
    }

    public string GetBlockedCraftMessage()
    {
        if (!MeetsRequirements())
        {
            return unavailableMessage;
        }

        if (IsArmorFullyRepaired())
        {
            return armorFullyRepairedMessage;
        }

        if (IsAtMaxAmmo())
        {
            return maxAmmoMessage;
        }

        if (!CanAfford())
        {
            return UsesObsidianCurrency ? unaffordableObsidianMessage : unaffordableMessage;
        }

        return string.Empty;
    }

    public bool Execute()
    {
        if (!CanCraft())
        {
            return false;
        }

        if (UsesObsidianCurrency)
        {
            if (!PlayerStats.SpendObsidianOre(obsidianCost))
            {
                return false;
            }
        }
        else if (!PlayerStats.SpendOre(oreCost))
        {
            return false;
        }

        switch (effectType)
        {
            case CraftEffectType.AddSecondaryWeaponAmmo:
                if (targetSecondaryWeapon == null)
                {
                    return false;
                }

                PlayerStats.AddSecondaryWeaponAmmo(
                    targetSecondaryWeapon.name,
                    ammoAmount,
                    targetSecondaryWeapon.maxAmmo
                );
                break;

            case CraftEffectType.CraftReinforcedArmor:
                PlayerStats.CraftReinforcedArmorUnit();
                break;

            case CraftEffectType.RepairReinforcedArmor:
                if (!PlayerStats.RepairReinforcedArmorUnit())
                {
                    return false;
                }
                break;
        }

        return true;
    }

    private static bool EvaluateRequirement(CraftRequirement requirement)
    {
        switch (requirement.type)
        {
            case CraftRequirementType.SecondaryWeaponAcquired:
                return requirement.secondaryWeapon != null
                    && PlayerStats.SecondaryWeapons.Contains(requirement.secondaryWeapon.name);
            case CraftRequirementType.HasReinforcedArmor:
                return PlayerStats.ArmorCapacity > 0;
            default:
                return true;
        }
    }
}
