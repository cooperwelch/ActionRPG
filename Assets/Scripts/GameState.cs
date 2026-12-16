using System;
using System.Collections.Generic;
using UnityEngine;

// All data that carries between scenes for one playthrough.
// PlayerStats, OverworldSubzoneContainer, and CheckpointSystem are the public API over this
// data; game code should keep using those rather than touching GameState directly.
//
// The current state is created automatically on first use, so any scene can be played
// directly without an init step. Call NewGame() to wipe it (e.g. starting a new run).
[Serializable]
public class GameState
{
    public PlayerState player = new PlayerState();
    public WorldState world = new WorldState();
    public CheckpointState checkpoint = new CheckpointState();

    private static GameState current;

    public static GameState Current
    {
        get
        {
            if (current == null) current = new GameState();
            return current;
        }
    }

    public static void NewGame()
    {
        current = new GameState();
    }

    // Also clears the state at the start of each play session in the editor if
    // "Enter Play Mode Options" ever disables domain reload (static data would otherwise survive).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        current = null;
    }
}

[Serializable]
public class PlayerState
{
    public const int DefaultInventoryCapacity = 4;

    public int attack = 1;
    public int defense = 1;
    public int defenseCapacity = 1;
    public int health = 6;
    public int healthCapacity = 6;
    public int armor = 0;
    public int armorCapacity = 0;

    // Fists are always acquired and are the default primary.
    public string meleeWeapon = MeleeController.UnarmedWeaponName;
    public List<string> meleeWeapons = new List<string> { MeleeController.UnarmedWeaponName };
    public string secondaryWeapon = null;
    public List<string> secondaryWeapons = new List<string>();
    public List<AmmoEntry> secondaryWeaponAmmo = new List<AmmoEntry>();

    public int ore = 0;
    public int obsidianOre = 0;
    public int denarius = 25;
    public List<string> keyItems = new List<string>();
    public int craftingHammerLevel = 1;
    public bool isCyclopsDefeated = false;

    public int inventoryCapacity = DefaultInventoryCapacity;
    // Item assets. Fine for carrying between scenes; saving to disk will need stable item IDs instead.
    public List<ItemDefinition> inventory = CreateEmptyInventory(DefaultInventoryCapacity);

    public List<string> powerupDestroy = new List<string>();
    public List<string> openedTreasureChests = new List<string>();
    public List<string> destroyedObsidianOreCaches = new List<string>();
    public List<string> overworldDestroyList = new List<string>();

    public static List<ItemDefinition> CreateEmptyInventory(int capacity)
    {
        List<ItemDefinition> slots = new List<ItemDefinition>(capacity);
        for (int i = 0; i < capacity; i++)
        {
            slots.Add(null);
        }

        return slots;
    }

    public PlayerState Clone()
    {
        PlayerState copy = new PlayerState
        {
            attack = attack,
            defense = defense,
            defenseCapacity = defenseCapacity,
            health = health,
            healthCapacity = healthCapacity,
            armor = armor,
            armorCapacity = armorCapacity,
            meleeWeapon = meleeWeapon,
            meleeWeapons = meleeWeapons != null ? new List<string>(meleeWeapons) : new List<string>(),
            secondaryWeapon = secondaryWeapon,
            secondaryWeapons = secondaryWeapons != null ? new List<string>(secondaryWeapons) : new List<string>(),
            secondaryWeaponAmmo = CloneAmmo(secondaryWeaponAmmo),
            ore = ore,
            obsidianOre = obsidianOre,
            denarius = denarius,
            keyItems = keyItems != null ? new List<string>(keyItems) : new List<string>(),
            craftingHammerLevel = craftingHammerLevel,
            isCyclopsDefeated = isCyclopsDefeated,
            inventoryCapacity = inventoryCapacity,
            inventory = inventory != null ? new List<ItemDefinition>(inventory) : CreateEmptyInventory(inventoryCapacity),
            powerupDestroy = powerupDestroy != null ? new List<string>(powerupDestroy) : new List<string>(),
            openedTreasureChests = openedTreasureChests != null ? new List<string>(openedTreasureChests) : new List<string>(),
            destroyedObsidianOreCaches = destroyedObsidianOreCaches != null
                ? new List<string>(destroyedObsidianOreCaches)
                : new List<string>(),
            overworldDestroyList = overworldDestroyList != null ? new List<string>(overworldDestroyList) : new List<string>(),
        };

        return copy;
    }

    private static List<AmmoEntry> CloneAmmo(List<AmmoEntry> source)
    {
        List<AmmoEntry> copy = new List<AmmoEntry>();
        if (source == null)
        {
            return copy;
        }

        foreach (AmmoEntry entry in source)
        {
            if (entry == null)
            {
                continue;
            }

            copy.Add(new AmmoEntry(entry.weaponName, entry.ammo));
        }

        return copy;
    }
}

// Dictionaries aren't serializable by Unity, so ammo is stored as a list of pairs.
[Serializable]
public class AmmoEntry
{
    public string weaponName;
    public int ammo;

    public AmmoEntry(string weaponName, int ammo)
    {
        this.weaponName = weaponName;
        this.ammo = ammo;
    }
}

[Serializable]
public class WorldState
{
    // Where the player re-enters the overworld after a subzone. Default: near the wrecked ship.
    public Vector2 lastEncounterPosition = new Vector2(6.3f, -2.8f);
    // Other handy start points:
    //   (21.54, 16.3) near Intro Forest South
    //   (16.5, 26)    near Intro Forest North
    //   (16.5, 32.5)  near Boat
    public OverworldSubzoneContainer.PlayerDirection lastEncounterDirection = OverworldSubzoneContainer.PlayerDirection.Down;
    public string lastEncounterSubzoneName = "";

    public Vector2 subzoneLevelStartPosition = Vector2.zero;
    public OverworldSubzoneContainer.PlayerDirection subzoneLevelStartDirection = OverworldSubzoneContainer.PlayerDirection.Up;
    public bool useSubzoneLevelStartPosition = false;

    public bool hasShownWreckedShipIntro = false;

    public WorldState Clone()
    {
        return new WorldState
        {
            lastEncounterPosition = lastEncounterPosition,
            lastEncounterDirection = lastEncounterDirection,
            lastEncounterSubzoneName = lastEncounterSubzoneName,
            subzoneLevelStartPosition = subzoneLevelStartPosition,
            subzoneLevelStartDirection = subzoneLevelStartDirection,
            useSubzoneLevelStartPosition = useSubzoneLevelStartPosition,
            hasShownWreckedShipIntro = hasShownWreckedShipIntro,
        };
    }
}

// Respawn metadata for the active checkpoint. Snapshots live here (not inside WorldState)
// so restoring the world copy cannot wipe the checkpoint record itself.
[Serializable]
public class CheckpointState
{
    public bool hasCheckpoint = false;
    public string activeCheckpointId = "";
    public string sceneName = "";
    public Vector2 position = Vector2.zero;
    public OverworldSubzoneContainer.PlayerDirection facing = OverworldSubzoneContainer.PlayerDirection.Right;
    public PlayerState playerSnapshot;
    public WorldState worldSnapshot;
}
