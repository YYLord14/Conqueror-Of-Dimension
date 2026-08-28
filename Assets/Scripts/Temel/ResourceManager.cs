using UnityEngine;
using TMPro; // TextMeshPro kullanımı için

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance;

    [Header("Kaynaklar")]
    public int wood = 100;
    public int food = 100;
    public int stone = 50;
    public int iron = 0;
    public int gold = 50;

    [Header("Nüfus ve Tüketim")]
    public int totalWorkers = 0;
    public int totalSoldiers = 0;

    [Header("UI Metin Referansları")]
    [SerializeField] private TMP_Text woodText;
    [SerializeField] private TMP_Text foodText;
    [SerializeField] private TMP_Text stoneText;
    [SerializeField] private TMP_Text ironText;
    [SerializeField] private TMP_Text goldText;

    private int currentDay = 1;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        UpdateResourceUI();
    }

    public void UpdateResourceUI()
    {
        if (woodText) woodText.text = $"Odun: {wood}";
        if (foodText) foodText.text = $"Yemek: {food}";
        if (stoneText) stoneText.text = $"Taş: {stone}";
        if (ironText) ironText.text = $"Demir: {iron}";
        if (goldText) goldText.text = $"Altın: {gold}";
    }

    // "Günü Bitir" butonuna basıldığında tetiklenecek fonksiyon
    public void OnEndTurnButtonPressed()
    {
        // Tüketim Hesabı: Her işçi ve asker günlük 10 yemek yer
        int totalFoodConsumption = (totalWorkers * 10) + (totalSoldiers * 10);
        
        food -= totalFoodConsumption;
        currentDay++;

        Debug.Log($"Gün {currentDay} başladı! Tüketilen Yemek: {totalFoodConsumption}. Kalan Yemek: {food}");

        if (food < 0)
        {
            Debug.LogWarning("Yemek tükendi! Halk/Askerler kıtlık çekiyor!");
        }

        UpdateResourceUI();
        
        // İleride burada Multiplayer senkronizasyonunu ve bina üretimlerini tetikleyeceğiz
    }
}