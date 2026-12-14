using UnityEngine;

[CreateAssetMenu(menuName = "Blackjack/Enemy Abilities/Vampire")]
public class Ability_Vampire : EnemyAbilityData
{
    // Hút máu: Gây 50% dmg, Hồi 50% dmg
    public override int OnModifyOutgoingDamage(int finalDamage, GameManager gm) => finalDamage / 2;

    public override void OnDamageResolved(GameManager gm, int damage)
    {
        if (damage <= 0) return;

        var vampire = gm.enemy;
        if (vampire.CurrentHP < vampire.maxHP)
        {
            vampire.Heal(damage);
            return;
        }

        // Initialize sets baseMaxHP to the scaled starting HP of this encounter.
        int growth = Mathf.Max(1, Mathf.RoundToInt(vampire.baseMaxHP * 0.1f));
        vampire.maxHP += growth;
        vampire.Heal(growth);
        int stacks = (vampire.maxHP - vampire.baseMaxHP) / growth;
        gm.ShowNotification($"<color=#FF7887>HUYẾT YẾN ×{stacks}  +{growth} MaxHP</color>");
    }
}
