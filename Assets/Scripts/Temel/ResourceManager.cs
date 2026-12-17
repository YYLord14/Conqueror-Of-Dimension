using UnityEngine;
using TMPro;
using ConquerorOfDimension;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Simulation;

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance;

    [Header("Kaynaklar (Aktif Yerel Oyuncu Görünümü)")]
    public int wood = 300;
    public int food = 300;
    public int stone = 150;
    public int iron = 0;
    public int gold = 50;

    [Header("Nüfus ve Tüketim")]
    public int totalWorkers = 0;
    public int totalSoldiers = 0;
    public int workerFoodPerDay = 5;
    public int soldierFoodPerDay = 3;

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

        if (RoomSettings.Instance != null)
        {
            ResourceBundle start = RoomSettings.Instance.startingResources;
            wood = start.wood;
            food = start.food;
            stone = start.stone;
            iron = start.iron;
            gold = start.gold;
            workerFoodPerDay = RoomSettings.Instance.workerFoodPerDay;
            soldierFoodPerDay = RoomSettings.Instance.soldierFoodPerDay;
        }
    }

    private void Start()
    {
        UpdateResourceUI();
    }

    public void SyncFromPlayerState(PlayerState state, int dayNumber)
    {
        if (state == null) return;

        wood = state.resources.wood;
        food = state.resources.food;
        stone = state.resources.stone;
        iron = state.resources.iron;
        gold = state.resources.gold;
        totalWorkers = state.GetUsedWorkers();
        totalSoldiers = state.GetTotalSoldierCount();
        currentDay = dayNumber;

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

    // "Hazır / Günü Bitir" butonuna basıldığında tetiklenecek fonksiyon
    public void OnEndTurnButtonPressed()
    {
        if (GamePhaseManager.Instance != null)
        {
            GamePhaseManager.Instance.SetLocalPlayerReady();
            return;
        }

        // GamePhaseManager sahnede yoksa tek kişilik yerel test modu
        int totalFoodConsumption = (totalWorkers * workerFoodPerDay) + (totalSoldiers * soldierFoodPerDay);
        food -= totalFoodConsumption;
        currentDay++;

        Debug.Log($"Gün {currentDay} başladı! Tüketilen Yemek: {totalFoodConsumption}. Kalan Yemek: {food}");

        if (food < 0)
        {
            Debug.LogWarning("Yemek tükendi! Halk/Askerler kıtlık çekiyor!");
        }

        UpdateResourceUI();
    }
}
