using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Base class for all equipment instances. Uses composition for modular functionality.
/// </summary>
public abstract class EquipmentInstance
{
    protected ItemData itemData;
    protected CombatActor owner;
    protected List<IEquipmentEffect> effects = new List<IEquipmentEffect>();
    
    public ItemData ItemData => itemData;
    public CombatActor Owner => owner;
    public string ItemID => itemData?.itemID ?? "";
    public string DisplayName => itemData?.displayName ?? "Unknown Equipment";
    
    public EquipmentInstance(ItemData data, CombatActor owner)
    {
        this.itemData = data;
        this.owner = owner;
        InitializeEffects();
    }
    
    protected virtual void InitializeEffects()
    {
        // Override in derived classes to add specific effect types
    }
    
    public virtual void OnEquipped() 
    {
        foreach (var effect in effects)
            effect.OnEquipped(this);
    }
    
    public virtual void OnUnequipped() 
    {
        foreach (var effect in effects)
            effect.OnUnequipped(this);
    }
    
    public T GetEffect<T>() where T : class, IEquipmentEffect
    {
        return effects.Find(e => e is T) as T;
    }
    
    public List<T> GetEffects<T>() where T : class, IEquipmentEffect
    {
        var result = new List<T>();
        foreach (var effect in effects)
        {
            if (effect is T typedEffect)
                result.Add(typedEffect);
        }
        return result;
    }
    
    public bool HasEffect<T>() where T : class, IEquipmentEffect
    {
        return effects.Find(e => e is T) != null;
    }
    
    protected void AddEffect(IEquipmentEffect effect)
    {
        if (effect != null && !effects.Contains(effect))
        {
            effects.Add(effect);
        }
    }
}