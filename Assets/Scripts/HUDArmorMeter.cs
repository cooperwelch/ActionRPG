using UnityEngine;

public class HUDArmorMeter : MonoBehaviour
{
    [SerializeField] private GameObject[] armorMeterFilled;
    [SerializeField] private GameObject[] armorMeterEmpty;
    [SerializeField] private string appearStateName = "Appear";
    [SerializeField] private string repairStateName = "Repair";

    private Animator[] armorSlotAnimators;

    private void Awake()
    {
        EnsureSlotAnimators();
    }

    private void Start()
    {
        RefreshFromPlayerStats();
    }

    public void RefreshFromPlayerStats()
    {
        SyncCapacitySlots(PlayerStats.ArmorCapacity);
        SetArmor(PlayerStats.Armor);
    }

    public void RefreshAfterCraft()
    {
        RefreshFromPlayerStats();
        PlaySlotAnimation(PlayerStats.ArmorCapacity - 1, appearStateName);
    }

    public void RefreshAfterRepair()
    {
        RefreshFromPlayerStats();
        PlaySlotAnimation(PlayerStats.Armor - 1, repairStateName);
    }

    public void SetArmor(int armor)
    {
        int capacity = GetActiveCapacity();
        armor = Mathf.Clamp(armor, 0, capacity);
        for (int i = 0; i < armorMeterFilled.Length; i++)
        {
            if (armorMeterFilled[i] != null)
            {
                armorMeterFilled[i].SetActive(i < armor);
            }
        }
    }

    public void Increment(int number)
    {
        if (number <= 0)
        {
            return;
        }

        int capacity = GetActiveCapacity();
        for (int i = 0; i < capacity; i++)
        {
            if (armorMeterFilled[i] != null && !armorMeterFilled[i].activeSelf)
            {
                armorMeterFilled[i].SetActive(true);
                number--;
                if (number == 0)
                {
                    return;
                }
            }
        }
    }

    public void Decrement(int number)
    {
        if (number <= 0)
        {
            return;
        }

        int capacity = GetActiveCapacity();
        for (int i = capacity; i-- > 0;)
        {
            if (armorMeterFilled[i] != null && armorMeterFilled[i].activeSelf)
            {
                armorMeterFilled[i].SetActive(false);
                number--;
                if (number == 0)
                {
                    return;
                }
            }
        }
    }

    private void SyncCapacitySlots(int capacity)
    {
        capacity = Mathf.Clamp(capacity, 0, armorMeterFilled != null ? armorMeterFilled.Length : 0);

        if (armorMeterEmpty != null)
        {
            for (int i = 0; i < armorMeterEmpty.Length; i++)
            {
                if (armorMeterEmpty[i] != null)
                {
                    armorMeterEmpty[i].SetActive(i < capacity);
                }
            }
        }

        if (armorMeterFilled == null)
        {
            return;
        }

        for (int i = capacity; i < armorMeterFilled.Length; i++)
        {
            if (armorMeterFilled[i] != null)
            {
                armorMeterFilled[i].SetActive(false);
            }
        }
    }

    private int GetActiveCapacity()
    {
        int maxSlots = armorMeterFilled != null ? armorMeterFilled.Length : 0;
        return Mathf.Min(PlayerStats.ArmorCapacity, maxSlots);
    }

    private void EnsureSlotAnimators()
    {
        int count = armorMeterFilled != null ? armorMeterFilled.Length : 0;
        if (armorSlotAnimators != null && armorSlotAnimators.Length == count)
        {
            return;
        }

        armorSlotAnimators = new Animator[count];
        for (int i = 0; i < count; i++)
        {
            if (armorMeterFilled[i] != null)
            {
                armorSlotAnimators[i] = armorMeterFilled[i].GetComponent<Animator>();
            }
        }
    }

    private void PlaySlotAnimation(int slotIndex, string stateName)
    {
        if (armorMeterFilled == null
            || slotIndex < 0
            || slotIndex >= armorMeterFilled.Length
            || string.IsNullOrEmpty(stateName))
        {
            return;
        }

        GameObject slot = armorMeterFilled[slotIndex];
        if (slot == null || !slot.activeInHierarchy)
        {
            return;
        }

        EnsureSlotAnimators();
        Animator animator = armorSlotAnimators[slotIndex];
        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
        {
            return;
        }

        int stateHash = Animator.StringToHash(stateName);
        if (!animator.HasState(0, stateHash))
        {
            return;
        }

        animator.Play(stateHash, 0, 0f);
        animator.Update(0f);
    }
}
