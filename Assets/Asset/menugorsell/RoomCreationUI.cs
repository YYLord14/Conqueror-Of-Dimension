using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ConquerorOfDimension;

public class RoomCreationUI : MonoBehaviour
{
    [Header("Dropdown Seçim Elemanları")]
    public TMP_Dropdown dimensionDropdown;
    public TMP_Dropdown playerCountDropdown;
    public TMP_Dropdown allianceDropdown;
    public TMP_Dropdown dayDurationDropdown;

    [Header("Opsiyonel Gelişmiş Oda Ayarları UI")]
    public Toggle betrayalToggle;
    public TMP_InputField startingWoodInput;
    public TMP_InputField startingFoodInput;
    public TMP_InputField startingStoneInput;
    public TMP_InputField startingGoldInput;

    [Header("Panel ve Kamera Yönetimi")]
    public GameObject roomCreationPanel;
    public GameObject lobbyPanel;
    public TMP_Text lobbyRoomCodeText;

    [Header("Geçiş Kamerası (Opsiyonel)")]
    public GameObject lobbyCamera;
    public GameObject currentCamera;

    private void Start()
    {
        SetupDropdownDefaults();
        L.OnLanguageChanged += OnLanguageChanged;
    }

    private void OnDestroy()
    {
        L.OnLanguageChanged -= OnLanguageChanged;
    }

    private void OnLanguageChanged(GameLanguage _)
    {
        SetupDropdownDefaults();
    }

    private void SetupDropdownDefaults()
    {
        if (dimensionDropdown != null)
        {
            dimensionDropdown.options.Clear();
            dimensionDropdown.options.Add(new TMP_Dropdown.OptionData("Dimension 2"));
            dimensionDropdown.value = 0;
            dimensionDropdown.RefreshShownValue();
        }

        if (playerCountDropdown != null)
        {
            int prev = playerCountDropdown.value;
            playerCountDropdown.options.Clear();
            for (int i = 2; i <= 8; i++)
            {
                playerCountDropdown.options.Add(new TMP_Dropdown.OptionData($"{i} {L.T("Players", "Oyuncu")}"));
            }
            playerCountDropdown.value = Mathf.Clamp(prev, 0, playerCountDropdown.options.Count - 1);
            playerCountDropdown.RefreshShownValue();
        }

        if (allianceDropdown != null)
        {
            int prev = allianceDropdown.value;
            allianceDropdown.options.Clear();
            allianceDropdown.options.Add(new TMP_Dropdown.OptionData(L.T("Free For All (FFA)", "Herkes Tek (FFA)")));
            allianceDropdown.options.Add(new TMP_Dropdown.OptionData(L.T("Duel (1v1)", "Teke Tek (1v1)")));
            allianceDropdown.options.Add(new TMP_Dropdown.OptionData(L.T("Teams (2v2)", "Takımlı (2v2)")));
            allianceDropdown.options.Add(new TMP_Dropdown.OptionData(L.T("Teams (3v3)", "Takımlı (3v3)")));
            allianceDropdown.options.Add(new TMP_Dropdown.OptionData(L.T("Teams (4v4)", "Takımlı (4v4)")));
            allianceDropdown.options.Add(new TMP_Dropdown.OptionData(L.T("Three Teams (2v2v2)", "Üçlü Takım (2v2v2)")));
            allianceDropdown.value = Mathf.Clamp(prev, 0, allianceDropdown.options.Count - 1);
            allianceDropdown.RefreshShownValue();
        }

        if (dayDurationDropdown != null)
        {
            int prev = dayDurationDropdown.value;
            dayDurationDropdown.options.Clear();
            for (int i = 1; i <= 10; i++)
            {
                dayDurationDropdown.options.Add(new TMP_Dropdown.OptionData($"{i} {L.T("Min", "Dakika")}"));
            }
            dayDurationDropdown.value = prev > 0 ? Mathf.Clamp(prev, 0, 9) : 4;
            dayDurationDropdown.RefreshShownValue();
        }
    }

    public void CreateRoom()
    {
        if (RoomSettings.Instance == null)
        {
            Debug.LogError("RoomSettingsManager not found in scene!");
            return;
        }

        RoomSettings.Instance.selectedDimension = dimensionDropdown != null ? dimensionDropdown.value + 2 : 2;
        RoomSettings.Instance.maxPlayers = playerCountDropdown != null ? playerCountDropdown.value + 2 : 2;

        if (allianceDropdown != null && allianceDropdown.options.Count > 0)
        {
            RoomSettings.Instance.allianceType = allianceDropdown.options[allianceDropdown.value].text;
            RoomSettings.Instance.allianceMode = ParseAllianceMode(allianceDropdown.value);
        }

        int selectedMinutes = dayDurationDropdown != null ? dayDurationDropdown.value + 1 : 5;
        RoomSettings.Instance.dayDurationInSeconds = selectedMinutes * 60;

        if (betrayalToggle != null)
        {
            RoomSettings.Instance.allowBetrayal = betrayalToggle.isOn;
        }

        ApplyOptionalResourceInputs(RoomSettings.Instance);

        string code = RoomSettings.Instance.GenerateRoomCode();

        if (lobbyRoomCodeText != null)
        {
            lobbyRoomCodeText.text = L.T("Room Code: ", "Oda Kodu: ") + code;
        }

        if (roomCreationPanel != null) roomCreationPanel.SetActive(false);
        if (lobbyPanel != null) lobbyPanel.SetActive(true);

        if (currentCamera != null) currentCamera.SetActive(false);
        if (lobbyCamera != null) lobbyCamera.SetActive(true);
    }

    private AllianceMode ParseAllianceMode(int dropdownIndex)
    {
        switch (dropdownIndex)
        {
            case 0: return AllianceMode.FreeForAll;
            case 1: return AllianceMode.Teams1v1;
            case 2: return AllianceMode.Teams2v2;
            case 3: return AllianceMode.Teams3v3;
            case 4: return AllianceMode.Teams4v4;
            case 5: return AllianceMode.Teams2v2v2;
            default: return AllianceMode.FreeForAll;
        }
    }

    private void ApplyOptionalResourceInputs(RoomSettings settings)
    {
        ResourceBundle start = settings.startingResources;
        if (TryParseNonNegative(startingWoodInput, out int w)) start.wood = w;
        if (TryParseNonNegative(startingFoodInput, out int f)) start.food = f;
        if (TryParseNonNegative(startingStoneInput, out int s)) start.stone = s;
        if (TryParseNonNegative(startingGoldInput, out int g)) start.gold = g;
        settings.startingResources = start;
    }

    private static bool TryParseNonNegative(TMP_InputField field, out int value)
    {
        value = 0;
        if (field == null || string.IsNullOrWhiteSpace(field.text)) return false;
        return int.TryParse(field.text.Trim(), out value) && value >= 0;
    }
}
