using UnityEngine;

/// <summary>
/// Turn-based cooldown handler for individual weapons/abilities.
/// Non-MonoBehaviour class for use in composition.
/// </summary>
public class CooldownHandler
{
    private int baseCooldown;
    private int remainingCooldown;
    
    public int BaseCooldown => baseCooldown;
    public int RemainingCooldown => remainingCooldown;
    public bool IsReady => remainingCooldown <= 0;
    
    public CooldownHandler(int cooldown)
    {
        baseCooldown = cooldown;
        remainingCooldown = 0;
    }
    
    public void StartCooldown()
    {
        remainingCooldown = baseCooldown;
        Debug.Log($"[CooldownHandler] Started cooldown: {remainingCooldown} turns");
    }
    
    public void ProcessTurn()
    {
        if (remainingCooldown > 0)
        {
            remainingCooldown--;
            Debug.Log($"[CooldownHandler] Cooldown reduced to {remainingCooldown} turns");
        }
    }
    
    public void Reset()
    {
        remainingCooldown = 0;
    }
    
    public void ModifyCooldown(int modifier)
    {
        remainingCooldown = Mathf.Max(0, remainingCooldown + modifier);
    }
    
    public void SetCooldown(int cooldown)
    {
        this.baseCooldown = cooldown;
    }
}