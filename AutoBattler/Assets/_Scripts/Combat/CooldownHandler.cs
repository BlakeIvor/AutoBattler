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

    // Allow specifying an initial remaining cooldown when creating the handler
    public CooldownHandler(int cooldown, int initialRemaining = 0)
    {
        baseCooldown = cooldown;
        remainingCooldown = Mathf.Max(0, initialRemaining);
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

    /// <summary>
    /// Modify the remaining cooldown by a signed value (can increase or decrease).
    /// </summary>
    public void ModifyCooldown(int modifier)
    {
        remainingCooldown = Mathf.Max(0, remainingCooldown + modifier);
    }

    /// <summary>
    /// Set the base cooldown (duration) for this handler.
    /// </summary>
    public void SetCooldown(int cooldown)
    {
        this.baseCooldown = cooldown;
    }

    /// <summary>
    /// Explicitly set the remaining cooldown (useful for initial delayed-ready behavior).
    /// </summary>
    public void SetRemaining(int remaining)
    {
        remainingCooldown = Mathf.Max(0, remaining);
    }

    /// <summary>
    /// Start the handler with a specific remaining cooldown (alias for SetRemaining).
    /// </summary>
    public void StartWith(int turns)
    {
        SetRemaining(turns);
        Debug.Log($"[CooldownHandler] Initialized with {remainingCooldown} remaining turns");
    }
}