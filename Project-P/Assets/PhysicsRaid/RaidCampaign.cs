using System;
using UnityEngine;

public enum RaidObjective { Rescue, Sweep, Defuse }
public enum RaidPart { Brake, Optic }
public readonly struct RaidContract
{
    public readonly string name, difficulty, orders;
    public readonly int tier, reward;
    public readonly RaidObjective objective;
    public RaidContract(string name, string difficulty, string orders, int tier, int reward, RaidObjective objective)
    {
        this.name = name; this.difficulty = difficulty; this.orders = orders;
        this.tier = tier; this.reward = reward; this.objective = objective;
    }
    public static RaidContract Get(int index, RaidRules rules) => index switch
    {
        0 => new RaidContract("Safe passage", "Standard", "Free the captive upstairs. Escort them back to the marked entry zone.", 0, rules.clearReward, RaidObjective.Rescue),
        1 => new RaidContract("Station sweep", "Veteran", "Clear both floors of armed hostiles.", 1, rules.clearReward * 2, RaidObjective.Sweep),
        2 => new RaidContract("Short fuse", "Severe", "Reach the upstairs device and hold interact until it is disarmed.", 2, rules.clearReward * 3, RaidObjective.Defuse),
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };
}

[Serializable]
public sealed class RaidInventory
{
    public int credits, power, owned, equipped;
    public int[] ammo = {48, 120, 3, 2};
    static readonly int[] Packs = {24, 60, 2, 1};
    static readonly int[] Prices = {9, 18, 18, 24};
    public static int Pack(int slot) => Packs[slot];
    public static int Price(int slot) => Prices[slot];
    public static int PartPrice(RaidPart part) => part == RaidPart.Brake ? 26 : 38;
    static int Bit(int slot, RaidPart part) => 1 << (slot * 2 + (int)part);
    public bool Has(int slot, RaidPart part) => slot >= 0 && slot < 2 && (equipped & Bit(slot,part)) != 0;
    public bool Owns(int slot, RaidPart part) => slot >= 0 && slot < 2 && (owned & Bit(slot,part)) != 0;
    public bool Use(int slot)
    {
        if ((uint)slot >= 4 || ammo[slot] <= 0) return false;
        ammo[slot]--;
        return true;
    }
    public bool BuyAmmo(int slot)
    {
        if ((uint)slot >= 4 || credits < Price(slot)) return false;
        credits -= Price(slot); ammo[slot] += Pack(slot);
        return true;
    }
    public bool Fit(int slot, RaidPart part)
    {
        if ((uint)slot >= 2) return false;
        int bit = Bit(slot, part);
        if ((owned & bit) == 0)
        {
            if (credits < PartPrice(part)) return false;
            credits -= PartPrice(part); owned |= bit;
        }
        equipped ^= bit;
        return true;
    }
    public bool Upgrade(int price)
    {
        if (credits < price) return false;
        credits -= price; power++;
        return true;
    }
    public void IssueSidearm() => ammo[0] = Mathf.Max(12, ammo[0]);
    public bool Valid => credits >= 0 && power >= 0 && ammo != null && ammo.Length == 4 && Array.TrueForAll(ammo, n => n >= 0);
}

public static class RaidProfile
{
    const string Key = "PhysicsRaid.Quartermaster.v1";
    public static RaidInventory Load()
    {
        if (PlayerPrefs.HasKey(Key))
        {
            try
            {
                var stock = JsonUtility.FromJson<RaidInventory>(PlayerPrefs.GetString(Key));
                if (stock != null && stock.Valid) return stock;
            }
            catch (ArgumentException) { }
        }
        return new RaidInventory();
    }
    public static void Save(RaidInventory inventory)
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(inventory));
        PlayerPrefs.Save();
    }
}
