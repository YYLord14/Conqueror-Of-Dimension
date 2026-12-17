using UnityEngine;
using TMPro;
using ConquerorOfDimension;

public class JoinRoomUI : MonoBehaviour
{
    [Header("UI Elemanları")]
    public TMP_InputField roomCodeInput;
    public GameObject joinRoomPanel;
    public GameObject lobbyPanel;
    public TMP_Text lobbyRoomCodeText;

    [Header("Kamera Yönetimi")]
    public GameObject lobbyCamera;
    public GameObject currentCamera;

    public void JoinRoom()
    {
        if (roomCodeInput == null) return;
        string code = roomCodeInput.text.Trim().ToUpper();

        if (string.IsNullOrEmpty(code) || code.Length != 5)
        {
            Debug.LogWarning(L.T("Please enter a valid 5-character room code!", "Lütfen geçerli 5 haneli bir oda kodu girin!"));
            return;
        }

        if (RoomSettings.Instance != null)
        {
            RoomSettings.Instance.roomCode = code;
        }

        if (lobbyRoomCodeText != null)
        {
            lobbyRoomCodeText.text = L.T("Room Code: ", "Oda Kodu: ") + code;
        }

        if (joinRoomPanel != null) joinRoomPanel.SetActive(false);
        if (lobbyPanel != null) lobbyPanel.SetActive(true);

        if (currentCamera != null) currentCamera.SetActive(false);
        if (lobbyCamera != null) lobbyCamera.SetActive(true);
    }
}
