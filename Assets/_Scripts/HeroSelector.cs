using UnityEngine;

// Giữ callback cho các nút chọn Hero trực tiếp từ phiên bản cũ.
public class HeroSelector : MonoBehaviour
{
    public HeroData heroData;

    public void OnClickSelectHero()
    {
        if (GameDataHolder.Instance == null)
        {
            Debug.LogError("Thiếu GameDataHolder trong Scene!");
            return;
        }

        HeroSelectionManager.StartGame(heroData);
    }
}
