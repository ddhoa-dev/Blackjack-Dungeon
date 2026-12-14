using UnityEngine;

[CreateAssetMenu(menuName = "Blackjack/Buffs/Five Card Charlie")]
public class Buff_FiveCardCharlie : BuffData
{
    // Bonus damage theo cấp: 50%, 100%, 200%
    public float[] damageBonuses = { 0.5f, 1.0f, 2.0f };

    public float[] fourCardBonuses = { 0.4f, 0.7f, 1f };

    public override string GetDescription(int level)
    {
        int index = Mathf.Clamp(level - 1, 0, damageBonuses.Length - 1);
        return $"Thắng với 4 lá: +{fourCardBonuses[index] * 100}% DMG. Đủ 5 lá không Quắc: thắng ngay, +{damageBonuses[index] * 100}% DMG.";
    }

    public override int ModifyPlayerDamage(int finalDamage, GameManager gm, int level)
    {
        if (gm.playerHand.Count != 4) return finalDamage;
        float bonus = fourCardBonuses[Mathf.Clamp(level - 1, 0, fourCardBonuses.Length - 1)];
        return finalDamage + Mathf.RoundToInt(finalDamage * bonus);
    }

    public override void OnPostPlayerHit(GameManager gm, int level)
    {
        // 1. Lấy dữ liệu bài hiện tại
        // Lưu ý: Cần đảm bảo GameManager có hàm CalculateScore public hoặc truy cập được
        int score = gm.CalculateScore(gm.playerHand);
        int cardCount = gm.playerHand.Count;

        // 2. Kiểm tra điều kiện: Chưa Quắc VÀ Đủ 5 lá
        if (score <= 21 && cardCount >= 5)
        {
            // 3. Tính bonus
            int index = Mathf.Clamp(level - 1, 0, damageBonuses.Length - 1);
            float bonus = damageBonuses[index];

            // 4. Gọi GameManager xử lý thắng
            // Cần thêm hàm MultiplyTempDamage trong GameManager như bạn đã làm ở các bước trước
            gm.MultiplyTempDamage(1 + bonus, buff: new RuntimeBuff(this, level));

            gm.isInstantWin = true; // Đánh dấu thắng ngay

            // Ép thắng (truyền false để báo không bị bust)
            gm.ResolveCombat(false);
        }
    }
}