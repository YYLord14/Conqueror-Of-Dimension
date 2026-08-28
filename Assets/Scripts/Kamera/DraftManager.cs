using System.Collections.Generic;
using UnityEngine;

public class DraftManager : MonoBehaviour
{
    public static DraftManager Instance;

    [Header("Draft Ayarları")]
    [SerializeField] private int totalPlayers = 4; // Oyuncu sayısı (2-8)
    [SerializeField] private int maxRegionsPerPlayer = 5; // Herkes kaç bölge seçecek
    
    [Header("Oyuncu Renkleri")]
    [SerializeField] private List<Color> playerColors = new List<Color>
    {
        Color.red, Color.blue, Color.yellow, Color.green,
        Color.magenta, Color.cyan, new Color(1f, 0.5f, 0f), Color.gray
    };

    private int currentTurnPlayerID = 0; // Sıra kimde (0 = 1. Oyuncu)
    private Dictionary<int, int> playerRegionCounts = new Dictionary<int, int>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // Oyuncu bölge sayılarını sıfırla
        for (int i = 0; i < totalPlayers; i++)
        {
            playerRegionCounts[i] = 0;
        }
    }

    public void OnRegionClicked(Region region)
    {
        // Sıradaki oyuncunun kaçıncı bölgesini seçtiğini kontrol et
        int currentSelectedCount = playerRegionCounts[currentTurnPlayerID];

        if (currentSelectedCount >= maxRegionsPerPlayer)
        {
            Debug.LogWarning($"Oyuncu {currentTurnPlayerID + 1} zaten maksimum bölge sayısına ({maxRegionsPerPlayer}) ulaştı!");
            return;
        }

        // İlk seçtiği bölge BAŞKENT olur
        bool isCapital = (currentSelectedCount == 0);

        // Bölgeyi oyuncuya ata
        Color colorToAssign = playerColors[currentTurnPlayerID % playerColors.Count];
        region.SetOwner(currentTurnPlayerID, colorToAssign, isCapital);

        // Oyuncunun seçtiği bölge sayısını artır
        playerRegionCounts[currentTurnPlayerID]++;

        Debug.Log($"Oyuncu {currentTurnPlayerID + 1}, {region.regionName} bölgesini seçti. (Toplam: {playerRegionCounts[currentTurnPlayerID]}/{maxRegionsPerPlayer})");

        // Sırayı bir sonraki oyuncuya geçir
        AdvanceTurn();
    }

    private void AdvanceTurn()
    {
        // Tüm oyuncular 5 bölgeyi de seçti mi kontrol et
        bool allDraftsCompleted = true;
        foreach (var pair in playerRegionCounts)
        {
            if (pair.Value < maxRegionsPerPlayer)
            {
                allDraftsCompleted = false;
                break;
            }
        }

        if (allDraftsCompleted)
        {
            Debug.Log("SEÇİM EVRESİ BİTTİ! Bütün oyuncular bölgelerini seçti. Ana oyun başlıyor...");
            // Burada Asıl Oyun / Ekonomi Fazını başlatacağız
            return;
        }

        // Sırayı sonraki oyuncuya aktar
        currentTurnPlayerID = (currentTurnPlayerID + 1) % totalPlayers;

        // Eğer sonraki oyuncu zaten haklarını doldurduysa boşta kalan birini bul
        while (playerRegionCounts[currentTurnPlayerID] >= maxRegionsPerPlayer)
        {
            currentTurnPlayerID = (currentTurnPlayerID + 1) % totalPlayers;
        }

        Debug.Log($"Sıra Şimdi Oyuncu {currentTurnPlayerID + 1}'de!");
    }
}