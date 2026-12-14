using UnityEngine;

[CreateAssetMenu(menuName = "Blackjack/Enemy Abilities/Vampire")]
public class Ability_Vampire : EnemyAbilityData
{
    // Hút máu: Gây 50% dmg, Hồi 50% dmg
    public override int OnModifyOutgoingDamage(int finalDamage, GameManager gm) => finalDamage / 2;

    public override void OnDamageResolved(GameManager gm, int damage)
    {
        if (damage > 0) gm.enemy.Heal(damage);
    }
}
