using UnityEngine;
using TMPro;

public class RoomCreationUI : MonoBehaviour
{
    [Header("Dropdown Seçim Elemanları")]
    public TMP_Dropdown dimensionDropdown;
    public TMP_Dropdown playerCountDropdown;
    public TMP_Dropdown allianceDropdown;
    public TMP_Dropdown dayDurationDropdown;

    [Header("Panel ve Kamera Yönetimi")]
    public GameObject roomCreationPanel; // Oda Kur UI Paneli
    public GameObject lobbyPanel;        // Bekleme Ekranı UI Paneli
    public TMP_Text lobbyRoomCodeText;   // Lobby'deki "Oda Kodu: X7K9P" yazısı

    [Header("Geçiş Kamerası (Opsiyonel)")]
    public GameObject lobbyCamera;      // Bekleme ekranına geçiş kamerası
    public GameObject currentCamera;    // Mevcut oda kurma kamerası

    private void Start()
    {
        SetupDropdownDefaults();
    }

    private void SetupDropdownDefaults()
    {
        // Şimdilik sadece Dimension 2 seçilebilir
        if (dimensionDropdown != null)
        {
            dimensionDropdown.options.Clear();
            dimensionDropdown.options.Add(new TMP_Dropdown.OptionData("Dimension 2"));
            dimensionDropdown.value = 0;
            dimensionDropdown.RefreshShownValue();
        }

        // Oyuncu Sayısı seçenekleri (2 - 6)
        if (playerCountDropdown != null)
        {
            playerCountDropdown.options.Clear();
            for (int i = 2; i <= 6; i++)
            {
                playerCountDropdown.options.Add(new TMP_Dropdown.OptionData(i + " Oyuncu"));
            }
            playerCountDropdown.value = 0; // Varsayılan: 2 Oyuncu
            playerCountDropdown.RefreshShownValue();
        }

        // İttifak seçenekleri
        if (allianceDropdown != null)
        {
            allianceDropdown.options.Clear();
            allianceDropdown.options.Add(new TMP_Dropdown.OptionData("Teke Tek (1v1)"));
            allianceDropdown.options.Add(new TMP_Dropdown.OptionData("Takımlı (2v2)"));
            allianceDropdown.value = 0;
            allianceDropdown.RefreshShownValue();
        }

        // Gün Süresi seçenekleri (1-5 Dakika)
        if (dayDurationDropdown != null)
        {
            dayDurationDropdown.options.Clear();
            for (int i = 1; i <= 5; i++)
            {
                dayDurationDropdown.options.Add(new TMP_Dropdown.OptionData(i + " Dakika"));
            }
            dayDurationDropdown.value = 0; // Varsayılan: 1 Dakika
            dayDurationDropdown.RefreshShownValue();
        }
    }

    // "Create" butonuna tıklandığında çalışacak fonksiyon
    public void CreateRoom()
    {
        if (RoomSettings.Instance == null)
        {
            Debug.LogError("Sahnede RoomSettingsManager nesnesi bulunamadı!");
            return;
        }

        // 1. Seçimleri RoomSettings içine aktar
        RoomSettings.Instance.selectedDimension = 2; // Sabit Dimension 2
        RoomSettings.Instance.maxPlayers = playerCountDropdown.value + 2; // 0 index = 2 oyuncu
        RoomSettings.Instance.allianceType = allianceDropdown.options[allianceDropdown.value].text;
        
        // Dakikayı saniyeye çevir (1 dk = 60s, 2 dk = 120s vb.)
        int selectedMinutes = dayDurationDropdown.value + 1;
        RoomSettings.Instance.dayDurationInSeconds = selectedMinutes * 60;

        // 2. 5 Haneli Davet Kodu Üret
        string code = RoomSettings.Instance.GenerateRoomCode();

        // 3. Lobby Ekranındaki Kod Yazısını Güncelle
        if (lobbyRoomCodeText != null)
        {
            lobbyRoomCodeText.text = "Oda Kodu: " + code;
        }

        // 4. Görünürlük ve Kamera Geçişleri
        if (roomCreationPanel != null) roomCreationPanel.SetActive(false);
        if (lobbyPanel != null) lobbyPanel.SetActive(true);

        if (currentCamera != null) currentCamera.SetActive(false);
        if (lobbyCamera != null) lobbyCamera.SetActive(true);

        Debug.Log($"Oda Oluşturuldu! KOD: {code} | Oyuncu: {RoomSettings.Instance.maxPlayers} | Gün Süresi: {RoomSettings.Instance.dayDurationInSeconds}s");
    }
}