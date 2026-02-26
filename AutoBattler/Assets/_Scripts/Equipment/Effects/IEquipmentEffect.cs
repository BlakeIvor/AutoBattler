/// <summary>
/// Base interface for all equipment effects
/// </summary>
public interface IEquipmentEffect
{
    string EffectName { get; }
    string Description { get; }
    void OnEquipped(EquipmentInstance equipment);
    void OnUnequipped(EquipmentInstance equipment);
}

/// <summary>
/// Effects that trigger when a weapon is cast/used
/// </summary>
public interface ICastEffect : IEquipmentEffect
{
    void OnCast(WeaponInstance weapon, CombatActor target);
}

/// <summary>
/// Effects that modify damage when hits are calculated
/// </summary>
public interface IHitEffect : IEquipmentEffect
{
    int OnHit(WeaponInstance weapon, CombatActor target, int damage);
}

/// <summary>
/// Effects that trigger after combat action completes
/// </summary>
public interface ICompletionEffect : IEquipmentEffect
{
    void OnComplete(WeaponInstance weapon, CombatActor target, int damageDealt);
}

/// <summary>
/// General weapon effects (can implement multiple specific interfaces)
/// </summary>
public interface IWeaponEffect : IEquipmentEffect
{
    int ModifyDamage(WeaponInstance weapon, CombatActor target, int baseDamage);
}

/// <summary>
/// Defensive effects for armor
/// </summary>
public interface IDefensiveEffect : IEquipmentEffect
{
    int ModifyIncomingDamage(ArmorInstance armor, CombatActor attacker, int incomingDamage);
}

/// <summary>
/// Reactive effects for armor (thorns, reflect, etc.)
/// </summary>
public interface IReactiveEffect : IEquipmentEffect
{
    void OnDamageReceived(ArmorInstance armor, CombatActor attacker, int damageReceived);
}