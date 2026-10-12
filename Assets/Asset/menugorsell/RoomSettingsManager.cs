using UnityEngine;

public class RoomSettings : MonoBehaviour
{
    public static RoomSettings Instance;

    [Header("Oda Ayarları")]
    public int selectedDimension = 2; // Şimdilik varsayılan 2
    public int maxPlayers = 2;        // 2, 3, 4, 5, 6
    public string allianceType = "1v1"; // "1v1v1v1" veya "2v2" vb.
    public int dayDurationInSeconds = 60; // 60, 120, 180, 240, 300 saniye

    [Header("Oda Bilgisi")]
    public string roomCode = "";      // Üretilecek 5 haneli davet kodu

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
}