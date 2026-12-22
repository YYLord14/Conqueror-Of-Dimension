using UnityEngine;
using ConquerorOfDimension;

public class RoomSettings : MonoBehaviour
{
    public static RoomSettings Instance;

    [Header("Oda Ayarları")]
    public bool isTutorialMode = false;
    public int selectedDimension = 2;
    [Range(2, 8)] public int maxPlayers = 2;
    public string allianceType = "Herkes Tek (FFA)";
    public AllianceMode allianceMode = AllianceMode.FreeForAll;
    public bool allowBetrayal = false;
    public bool eliminateOnCapitalLoss = false;
    public int firstDayDurationInSeconds = 360; // İlk gün varsayılan 6 dk
    public int dayDurationInSeconds = 180;      // Kalan günler varsayılan 3 dk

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
    public int[] playerColorIndices = { 0, 1, 2, 3, 4, 5, 6, 7 };
    public int[] playerTeamIds = { 0, 1, 0, 1, 0, 1, 0, 1 };
    public string[] playerNames = new string[8];

    public static readonly Color[] PlayerColorPalette =
    {
        new Color(0.82f, 0.14f, 0.16f, 1f), // Kırmızı
        new Color(0.12f, 0.35f, 0.80f, 1f), // Mavi
        new Color(0.12f, 0.56f, 0.24f, 1f), // Yeşil
        new Color(0.78f, 0.48f, 0.06f, 1f), // Turuncu
        new Color(0.52f, 0.16f, 0.70f, 1f), // Mor
        new Color(0.06f, 0.55f, 0.58f, 1f), // Turkuaz
        new Color(0.48f, 0.25f, 0.14f, 1f), // Kahverengi
        new Color(0.24f, 0.24f, 0.27f, 1f), // Koyu Gri
        new Color(0.92f, 0.78f, 0.08f, 1f), // Sarı
        new Color(0.90f, 0.34f, 0.62f, 1f)  // Pembe
    };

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

    public bool IsTeamMode()
    {
        return allianceMode != AllianceMode.FreeForAll && allianceMode != AllianceMode.Teams1v1;
    }

    public int GetMaxTeamCount()
    {
        switch (allianceMode)
        {
            case AllianceMode.Teams2v2v2: return 3;
            case AllianceMode.Teams2v2:
            case AllianceMode.Teams3v3:
            case AllianceMode.Teams4v4: return 2;
            default: return 1;
        }
    }

    public static string GetColorDisplayName(int colorIdx)
    {
        switch (Mathf.Abs(colorIdx) % PlayerColorPalette.Length)
        {
            case 0: return L.T("Red", "Kırmızı");
            case 1: return L.T("Blue", "Mavi");
            case 2: return L.T("Green", "Yeşil");
            case 3: return L.T("Orange", "Turuncu");
            case 4: return L.T("Purple", "Mor");
            case 5: return L.T("Cyan", "Turkuaz");
            case 6: return L.T("Brown", "Kahverengi");
            case 7: return L.T("Dark Gray", "Koyu Gri");
            case 8: return L.T("Yellow", "Sarı");
            default: return L.T("Pink", "Pembe");
        }
    }

    public Color GetPlayerColor(int playerIndex)
    {
        int slot = Mathf.Clamp(playerIndex, 0, playerColorIndices.Length - 1);
        int paletteIdx = Mathf.Abs(playerColorIndices[slot]) % PlayerColorPalette.Length;
        return PlayerColorPalette[paletteIdx];
    }

    public string GetPlayerName(int playerIndex)
    {
        int slot = Mathf.Clamp(playerIndex, 0, 7);
        if (playerNames != null && slot < playerNames.Length && !string.IsNullOrWhiteSpace(playerNames[slot]))
            return playerNames[slot].Trim();

        if (slot == 0)
        {
            string saved = PlayerPrefs.GetString("COD_PlayerName", "");
            if (!string.IsNullOrWhiteSpace(saved)) return saved.Trim();
        }

        return L.T($"Player {slot + 1}", $"Oyuncu {slot + 1}");
    }

    public void ResetDefaultTeamsAndColors()
    {
        for (int i = 0; i < 8; i++)
        {
            playerColorIndices[i] = i;
            playerTeamIds[i] = GetDefaultTeamIdForPlayer(i);
        }
    }

    public int GetTeamIdForPlayer(int playerIndex)
    {
        if (!IsTeamMode()) return playerIndex;
        int slot = Mathf.Clamp(playerIndex, 0, playerTeamIds.Length - 1);
        return Mathf.Clamp(playerTeamIds[slot], 0, Mathf.Max(0, GetMaxTeamCount() - 1));
    }

    public int GetDefaultTeamIdForPlayer(int playerIndex)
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
