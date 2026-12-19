using UnityEngine;
using ConquerorOfDimension;

public class RoomSettings : MonoBehaviour
{
    public static RoomSettings Instance;

    [Header("Oda Ayarları")]
    public int selectedDimension = 2;
    [Range(2, 8)] public int maxPlayers = 2;
    public string allianceType = "Herkes Tek (FFA)";
    public AllianceMode allianceMode = AllianceMode.FreeForAll;
    public bool allowBetrayal = false;
    public int dayDurationInSeconds = 300; // Varsayılan 5 dk (host ayarlayabilir)

    [Header("Harita ve Draft Ayarları")]
    public MapPreset selectedMapPreset = MapPreset.TwinContinents16;
    [Min(2)] public int regionsPerPlayerInDraft = 5;

    [Header("Başlangıç Ekonomisi ve Denge")]
    public ResourceBundle startingResources = new ResourceBundle(300, 300, 150, 0, 50);
    [Min(1)] public int startingBasePopulation = 10;
    [Min(0)] public int workerFoodPerDay = 5;
    [Min(0)] public int soldierFoodPerDay = 3;

    [Header("Savaş Ayarları")]
    [Min(0.2f)] public float battleStepIntervalSeconds = 2f;

    [Header("Oda Bilgisi")]
    public string roomCode = "";

    private void Awake()
    {
        // Singleton Yapısı: Sahneler arası geçişte bu objenin tek kalmasını sağlar
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // 5 Haneli Rastgele Kod Üretici
    public string GenerateRoomCode()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        char[] stringChars = new char[5];
        for (int i = 0; i < stringChars.Length; i++)
        {
            stringChars[i] = chars[Random.Range(0, chars.Length)];
        }
        roomCode = new string(stringChars);
        return roomCode;
    }

    public int GetTeamIdForPlayer(int playerIndex)
    {
        switch (allianceMode)
        {
            case AllianceMode.Teams1v1:
            case AllianceMode.FreeForAll:
                return playerIndex;
            case AllianceMode.Teams2v2:
                return playerIndex / 2;
            case AllianceMode.Teams3v3:
                return playerIndex / 3;
            case AllianceMode.Teams4v4:
                return playerIndex / 4;
            case AllianceMode.Teams2v2v2:
                return playerIndex / 2;
            default:
                return playerIndex;
        }
    }
}
