using System;
using System.Collections.Generic;

public class PlayerStats {

    private float m_clickPower = 0.1f;
    private float m_craneSpeedMult = 1f;
    private float m_numberOfFishPerThrow = 1;
    private float m_sellingMult = 1f;
    private float m_fishingSpeedMult = 1f;
    private float m_bonusAutoClicksPerSecond = 0f;
    private float m_horrorScaling = 0.02f;
    private float m_net = 0f;

    private int m_money = 0;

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
            BaseStat.CraneSpeedMult => m_craneSpeedMult,
            BaseStat.NumberOfFishPerThrow => m_numberOfFishPerThrow,
            BaseStat.SellingMult => m_sellingMult,
            BaseStat.FishSpeedMult => m_fishingSpeedMult,
            BaseStat.BonusAutoClick => m_bonusAutoClicksPerSecond,
            BaseStat.FishSpawnRate => m_horrorScaling,
            BaseStat.Net => m_net,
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
            case BaseStat.CraneSpeedMult: SetCraneSpeedMult(upgrade.Value); break;
            case BaseStat.NumberOfFishPerThrow: SetFishPerThrow((int)upgrade.Value); break;
            case BaseStat.SellingMult: SetSellingMult(upgrade.Value); break;
            case BaseStat.FishSpeedMult: SetFishingSpeedMult(upgrade.Value); break;
            case BaseStat.BonusAutoClick: SetBonusAutoClicksPerSecond(upgrade.Value); break;
            case BaseStat.FishSpawnRate: SetFishSpawnScaling(upgrade.Value); break;
            case BaseStat.Net: SetNet(upgrade.Value); break;
        }
        Changed?.Invoke();
    }

    public int GetMoney() {
        return m_money;
    }

    public void AddMoney(int amount) {
        m_money += amount;
        Changed?.Invoke();
    }

    public float GetClickPower() {
        return m_clickPower;
    }

    public float GetCraneSpeedMult() {
        return m_craneSpeedMult;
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

    public float GetBonusAutoClicksPerSecond() {
        return m_bonusAutoClicksPerSecond;
    }

    public float SetFishSpawnScaling() {
        return m_horrorScaling;
    }

    public float GetNet() {
        return m_net;
    }

    public void SetClickPower(float newClickPower) {
        m_clickPower = newClickPower;
    }

    public void SetCraneSpeedMult(float newCraneSpeedMult) {
        m_craneSpeedMult = newCraneSpeedMult;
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

    public void SetBonusAutoClicksPerSecond(float newAutoClickPerSecond) {
        m_bonusAutoClicksPerSecond = newAutoClickPerSecond;
    }

    public void SetFishSpawnScaling(float newHorrorScaling) {
        m_horrorScaling = newHorrorScaling;
    }

    public void SetNet(float newNet) {
        m_net = newNet;
    }
}
