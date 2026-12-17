using UnityEngine;

// Changes the damage of an attack before it reaches the target
// (elemental weakness, upgrades, crits). Attackers look these up on
// themselves and apply them in order.
public interface IHitModifier
{
    float ModifyDamage(GameObject target, float damage);
}
