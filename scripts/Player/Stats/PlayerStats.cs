
using System.Collections.Generic;

public class PlayerStats {

    private float m_clickPower = 0.1f;
    private float m_craneSpeedMult = 1f;
    private float m_numberOfFishPerThrow = 1;
    private float m_sellingMult = 1f;
    private float m_fishingSpeedMult = 1f;
    private float m_bonusAutoClicksPerSecond = 0f;
    private float m_horrorScaling = 0.02f;

    private List<Stat> m_currentStatList;

    public PlayerStats() {

    }

    public bool IsValid(Stat requiredStat)
    {
        if (requiredStat != null)
        {
            return m_currentStatList.Contains(requiredStat);
        }
        return true;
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

    public float GetHorrorScaling() {
        return m_horrorScaling;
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

    public void SetHorrorScaling(float newHorrorScaling) {
        m_horrorScaling = newHorrorScaling;
    }
}
