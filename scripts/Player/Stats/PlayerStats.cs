using System;
using System.Collections.Generic;

public class PlayerStats {

    private float m_clickPower = 0.1f;
    private float m_rigSpeedMult = 1f;
    private float m_numberOfFishPerThrow = 1;
    private float m_sellingMult = 1f;
    private float m_fishingSpeedMult = 1f;
    private float m_magnetRadius = 0f;        // m around the aimed point where fish are attracted
    private float m_horrorScaling = 0.02f;
    private float m_net = 0f;                // catch radius (m) around the hook
    private float m_pondCapacity = 0f;       // fish in the pond at once
    private float m_respawnRateMult = 1f;    // pond respawn delay multiplier (lower = faster)

    private int m_money = 0;
    private int m_totalEarned = 0;

    private List<Stat> m_currentStatList = new List<Stat>();

    public event Action Changed;

    public PlayerStats() {

    }

    public bool IsValid(Stat requiredStat)
    {
        if (requiredStat != null)
        {
            return HasStat(requiredStat);
        }
        return true;
    }

    public bool HasStat(Stat stat)
    {
        if (stat == null)
        {
            return false;
        }
        foreach (Stat owned in m_currentStatList)
        {
            if (owned.Matches(stat))
            {
                return true;
            }
        }
        return false;
    }

    public float GetStatValue(BaseStat stat)
    {
        return stat switch
        {
            BaseStat.ClickPower => m_clickPower,
            BaseStat.RigSpeedMult => m_rigSpeedMult,
            BaseStat.NumberOfFishPerThrow => m_numberOfFishPerThrow,
            BaseStat.SellingMult => m_sellingMult,
            BaseStat.FishSpeedMult => m_fishingSpeedMult,
            BaseStat.Magnet => m_magnetRadius,
            BaseStat.FishSpawnRate => m_horrorScaling,
            BaseStat.Net => m_net,
            BaseStat.PondCapacity => m_pondCapacity,
            BaseStat.RespawnRate => m_respawnRateMult,
            _ => 0f,
        };
    }

    public bool CanBuy(Upgrade upgrade)
    {
        return upgrade != null
            && !HasStat(upgrade.Stat)
            && AreRequirementsMet(upgrade)
            && m_money >= upgrade.Cost;
    }

    public bool AreRequirementsMet(Upgrade upgrade)
    {
        foreach (Upgrade required in upgrade.GetRequirements())
        {
            if (!IsValid(required.Stat))
            {
                return false;
            }
        }
        return true;
    }

    public List<Upgrade> GetMissingRequirements(Upgrade upgrade)
    {
        List<Upgrade> missing = new List<Upgrade>();
        foreach (Upgrade required in upgrade.GetRequirements())
        {
            if (!IsValid(required.Stat))
            {
                missing.Add(required);
            }
        }
        return missing;
    }

    public bool TryBuy(Upgrade upgrade)
    {
        if (!CanBuy(upgrade))
        {
            return false;
        }
        m_money -= upgrade.Cost;
        ApplyUpgrade(upgrade);
        return true;
    }

    public void ApplyUpgrade(Upgrade upgrade)
    {
        if (upgrade?.Stat == null)
        {
            return;
        }
        m_currentStatList.Add(upgrade.Stat);

        switch (upgrade.Stat.BaseStat)
        {
            case BaseStat.ClickPower: SetClickPower(upgrade.Value); break;
            case BaseStat.RigSpeedMult: SetRigSpeedMult(upgrade.Value); break;
            case BaseStat.NumberOfFishPerThrow: SetFishPerThrow((int)upgrade.Value); break;
            case BaseStat.SellingMult: SetSellingMult(upgrade.Value); break;
            case BaseStat.FishSpeedMult: SetFishingSpeedMult(upgrade.Value); break;
            case BaseStat.Magnet: SetMagnetRadius(upgrade.Value); break;
            case BaseStat.FishSpawnRate: SetFishSpawnScaling(upgrade.Value); break;
            case BaseStat.Net: SetNet(upgrade.Value); break;
            case BaseStat.PondCapacity: SetPondCapacity(upgrade.Value); break;
            case BaseStat.RespawnRate: SetRespawnRateMult(upgrade.Value); break;
        }
        Changed?.Invoke();
    }

    public int GetMoney() {
        return m_money;
    }

    public void AddMoney(int amount) {
        m_money += amount;
        if (amount > 0) {
            m_totalEarned += amount;
        }
        Changed?.Invoke();
    }

    public int GetTotalEarned() {
        return m_totalEarned;
    }

    public List<string> GetOwnedKeys() {
        List<string> keys = new List<string>();
        foreach (Stat owned in m_currentStatList) {
            keys.Add(owned.GetKey());
        }
        return keys;
    }

    public void Restore(int money, int totalEarned, ICollection<string> ownedKeys, IEnumerable<Upgrade> upgrades) {
        m_money = money;
        m_totalEarned = totalEarned;
        foreach (Tier tier in Enum.GetValues<Tier>()) {
            foreach (Upgrade upgrade in upgrades) {
                if (upgrade?.Stat == null || upgrade.Stat.Tier != tier || HasStat(upgrade.Stat)) {
                    continue;
                }
                if (ownedKeys.Contains(upgrade.Stat.GetKey())) {
                    ApplyUpgrade(upgrade);
                }
            }
        }
        Changed?.Invoke();
    }

    public float GetClickPower() {
        return m_clickPower;
    }

    public float GetRigSpeedMult() {
        return m_rigSpeedMult;
    }

    public float GetFishPerThrow() {
        return m_numberOfFishPerThrow;
    }

    public float GetSellingMult() {
        return m_sellingMult;
    }

    public float GetFishingSpeedMult() {
        return m_fishingSpeedMult;
    }

    public float GetMagnetRadius() {
        return m_magnetRadius;
    }

    public float GetFishSpawnScaling() {
        return m_horrorScaling;
    }

    public float GetNet() {
        return m_net;
    }

    public void SetClickPower(float newClickPower) {
        m_clickPower = newClickPower;
    }

    public void SetRigSpeedMult(float newRigSpeedMult) {
        m_rigSpeedMult = newRigSpeedMult;
    }

    public void SetFishPerThrow(int newFishPerThrow) {
        m_numberOfFishPerThrow = newFishPerThrow;
    }

    public void SetSellingMult(float newSellingMult) {
        m_sellingMult = newSellingMult;
    }

    public void SetFishingSpeedMult(float newFishingSpeedMult) {
        m_fishingSpeedMult = newFishingSpeedMult;
    }

    public void SetMagnetRadius(float newMagnetRadius) {
        m_magnetRadius = newMagnetRadius;
    }

    public void SetFishSpawnScaling(float newHorrorScaling) {
        m_horrorScaling = newHorrorScaling;
    }

    public void SetNet(float newNet) {
        m_net = newNet;
    }

    public float GetPondCapacity() {
        return m_pondCapacity;
    }

    public float GetRespawnRateMult() {
        return m_respawnRateMult;
    }

    public void SetPondCapacity(float newPondCapacity) {
        m_pondCapacity = newPondCapacity;
    }

    public void SetRespawnRateMult(float newRespawnRateMult) {
        m_respawnRateMult = newRespawnRateMult;
    }
}
