using UnityEngine;
using TMPro;

public class JoinRoomUI : MonoBehaviour
{
    [Header("UI Elemanları")]
    [Tooltip("5 haneli kodun yazılacağı Input Field")]
    public TMP_InputField roomCodeInput; 
    public GameObject joinRoomPanel;      // Odaya Katıl UI Paneli
    public GameObject lobbyPanel;         // Bekleme Ekranı (Lobby) Paneli
    public TMP_Text lobbyRoomCodeText;    // Lobby'deki "Oda Kodu: X7K9P" yazısı

    [Header("Kamera Yönetimi")]
    public GameObject lobbyCamera;       // Bekleme kamerasının objesi
    public GameObject currentCamera;     // Şu anki kameranız

    public void JoinRoom()
    {
        string code = roomCodeInput.text.Trim().ToUpper();

        // Kod kontrolü (5 haneli olmalı)
        if (string.IsNullOrEmpty(code) || code.Length != 5)
        {
            Debug.LogWarning("Lütfen geçerli 5 haneli bir oda kodu girin!");
            return;
        }

        // Kodu RoomSettings içine kaydet
        if (RoomSettings.Instance != null)
        {
            RoomSettings.Instance.roomCode = code;
        }

        // Lobby paneline kodu yazdır
        if (lobbyRoomCodeText != null)
        {
            lobbyRoomCodeText.text = "Oda Kodu: " + code;
        }

        // Panel ve Kamera geçişleri
        if (joinRoomPanel != null) joinRoomPanel.SetActive(false);
        if (lobbyPanel != null) lobbyPanel.SetActive(true);

        if (currentCamera != null) currentCamera.SetActive(false);
        if (lobbyCamera != null) lobbyCamera.SetActive(true);

        Debug.Log("Odaya Katılınıyor... Kod: " + code);
    }
}