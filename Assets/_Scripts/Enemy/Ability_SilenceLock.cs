using UnityEngine;

[CreateAssetMenu(menuName = "Blackjack/Enemy Abilities/Silence Lock")]
public class Ability_SilenceLock : EnemyAbilityData
{
    // --- 1. LOGIC CŨ: KHÓA BÀI ---
    public override void OnRoundStart(GameManager gm)
    {
        // Khóa nút Hit
        if (gm.hitButton) gm.hitButton.interactable = false;

        // Mở nút Double nếu đủ máu
        // (Sử dụng biến currentBet trong GameManager)
        if (gm.doubleButton)
        {
            // Kiểm tra xem người chơi có đủ máu để Double không
            bool canDouble = gm.player.CurrentHP >= gm.currentBet * 2;
            gm.doubleButton.interactable = canDouble;
        }

        // Thông báo
        if (gm.resultText) gm.resultText.text = "CẤM RÚT BÀI!";
        gm.ShowNotification("CẤM HIT");
    }

    public override bool OnDealerTurnStop(GameManager gm)
    {
        return true; // Dealer cũng không được rút thêm
    }

    public override int OnCalculateScoreBonus(int currentScore)
    {
        return Mathf.Clamp(21 - currentScore, 0, 2);
    }
}
