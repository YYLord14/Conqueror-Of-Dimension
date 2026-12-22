using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;

namespace ConquerorOfDimension.Networking
{
    public class OnlineSessionManager : MonoBehaviour
    {
        public static OnlineSessionManager Instance { get; private set; }

        public Lobby CurrentLobby { get; private set; }
        public bool IsOnlineSession => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        public bool IsHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;
        public string ActiveRoomCode { get; private set; } = string.Empty;
        public string StatusMessage { get; private set; } = string.Empty;

        public event Action OnLobbyUpdated;
        public event Action<string> OnStatusChanged;

        private float heartbeatTimer = 0f;
        private float pollTimer = 0f;
        private bool isBusy = false;

        public bool IsBusy => isBusy;

        private void Awake()
        {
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

        private void Update()
        {
            if (CurrentLobby == null) return;

            if (IsHost)
            {
                heartbeatTimer += Time.deltaTime;
                if (heartbeatTimer >= 15f)
                {
                    heartbeatTimer = 0f;
                    _ = SendHeartbeatSafeAsync();
                }
            }

            pollTimer += Time.deltaTime;
            if (pollTimer >= 2.2f)
            {
                pollTimer = 0f;
                _ = PollLobbySafeAsync();
            }
        }

        public static OnlineSessionManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("OnlineSessionManager");
            return go.AddComponent<OnlineSessionManager>();
        }

        private void EnsureNetworkManager()
        {
            if (NetworkManager.Singleton != null) return;

            GameObject nmGo = new GameObject("NetworkManager");
            DontDestroyOnLoad(nmGo);

            NetworkManager nm = nmGo.AddComponent<NetworkManager>();
            UnityTransport transport = nmGo.AddComponent<UnityTransport>();

            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = true
            };
        }

        private async Task<bool> EnsureServicesInitializedAsync()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    await UnityServices.InitializeAsync();
                }

                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }

                return true;
            }
            catch (Exception ex)
            {
                SetStatus(L.T(
                    $"Unity Services error: {ex.Message} (Link Project ID in Edit > Project Settings > Services, or use Offline Test.)",
                    $"Unity Servis hatası: {ex.Message} (Online için Edit > Project Settings > Services bağlayın veya Çevrimdışı Test kullanın.)"));
                return false;
            }
        }

        public async Task<bool> CreateOnlineRoomAsync(RoomSettings settings, string playerName)
        {
            if (isBusy || settings == null) return false;
            isBusy = true;
            SetStatus(L.T("Initializing Unity Lobby & Relay...", "Unity Lobby ve Relay başlatılıyor..."));

            try
            {
                EnsureNetworkManager();
                if (!await EnsureServicesInitializedAsync())
                {
                    isBusy = false;
                    return false;
                }

                int maxConnections = Mathf.Max(1, settings.maxPlayers - 1);
                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxConnections);
                string relayJoinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

#pragma warning disable 618
                RelayServerData relayData = new RelayServerData(allocation, "dtls");
#pragma warning restore 618
                UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
                transport.SetRelayServerData(relayData);

                if (!NetworkManager.Singleton.StartHost())
                {
                    SetStatus(L.T("Failed to start Netcode Host.", "Netcode Host başlatılamadı."));
                    isBusy = false;
                    return false;
                }

                CreateLobbyOptions options = new CreateLobbyOptions
                {
                    IsPrivate = true, // Kod ile katılma için özel lobi (6 haneli LobbyCode otomatik üretilir)
                    Player = CreatePlayerObject(playerName),
                    Data = BuildLobbyDataFromSettings(settings, relayJoinCode)
                };

                CurrentLobby = await LobbyService.Instance.CreateLobbyAsync("ConquerorOfDimension", settings.maxPlayers, options);
                ActiveRoomCode = CurrentLobby.LobbyCode;
                settings.roomCode = ActiveRoomCode;

                SetStatus(L.T($"Online room created! Share code: {ActiveRoomCode}", $"Online oda kuruldu! Kod: {ActiveRoomCode}"));
                OnLobbyUpdated?.Invoke();
                isBusy = false;
                return true;
            }
            catch (Exception ex)
            {
                SetStatus(L.T($"Create room failed: {ex.Message}", $"Oda kurulamadı: {ex.Message}"));
                ShutdownNetworkOnly();
                isBusy = false;
                return false;
            }
        }

        public async Task<bool> JoinOnlineRoomByCodeAsync(string code, string playerName)
        {
            if (isBusy) return false;

            string cleanCode = (code ?? string.Empty).Trim().ToUpperInvariant();
            if (cleanCode.Length < 5 || cleanCode.Length > 8)
            {
                SetStatus(L.T("Please enter a valid 5-6 character room code.", "Lütfen geçerli 5-6 haneli bir oda kodu girin."));
                return false;
            }

            isBusy = true;
            SetStatus(L.T($"Joining room {cleanCode}...", $"{cleanCode} odasına katılınıyor..."));

            try
            {
                EnsureNetworkManager();
                if (!await EnsureServicesInitializedAsync())
                {
                    isBusy = false;
                    return false;
                }

                JoinLobbyByCodeOptions joinOpts = new JoinLobbyByCodeOptions
                {
                    Player = CreatePlayerObject(playerName)
                };

                CurrentLobby = await LobbyService.Instance.JoinLobbyByCodeAsync(cleanCode, joinOpts);
                ActiveRoomCode = CurrentLobby.LobbyCode;

                if (RoomSettings.Instance != null)
                {
                    ApplyLobbyDataToSettings(CurrentLobby.Data, RoomSettings.Instance);
                    RoomSettings.Instance.roomCode = ActiveRoomCode;
                }

                if (!CurrentLobby.Data.TryGetValue("relayCode", out DataObject relayObj) || string.IsNullOrEmpty(relayObj.Value))
                {
                    SetStatus(L.T("Relay code missing in lobby.", "Lobide Relay kodu bulunamadı."));
                    isBusy = false;
                    return false;
                }

                JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(relayObj.Value);
#pragma warning disable 618
                RelayServerData relayData = new RelayServerData(joinAllocation, "dtls");
#pragma warning restore 618
                UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
                transport.SetRelayServerData(relayData);

                if (!NetworkManager.Singleton.StartClient())
                {
                    SetStatus(L.T("Failed to start Netcode Client.", "Netcode İstemci başlatılamadı."));
                    isBusy = false;
                    return false;
                }

                SetStatus(L.T($"Joined room {ActiveRoomCode}! Waiting for Host...", $"{ActiveRoomCode} odasına katılındı! Kurucu bekleniyor..."));
                OnLobbyUpdated?.Invoke();
                isBusy = false;
                return true;
            }
            catch (Exception ex)
            {
                SetStatus(L.T($"Join failed: {ex.Message}", $"Katılım başarısız: {ex.Message}"));
                ShutdownNetworkOnly();
                isBusy = false;
                return false;
            }
        }

        public void HostStartMatch()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost)
            {
                NetworkManager.Singleton.SceneManager.LoadScene("SampleScene", LoadSceneMode.Single);
            }
            else
            {
                StartOfflineLocalMatch();
            }
        }

        public void StartOfflineLocalMatch()
        {
            SceneManager.LoadScene("SampleScene");
        }

        public async Task LeaveRoomAsync()
        {
            try
            {
                if (CurrentLobby != null && AuthenticationService.Instance.IsSignedIn)
                {
                    if (IsHost)
                    {
                        await LobbyService.Instance.DeleteLobbyAsync(CurrentLobby.Id);
                    }
                    else
                    {
                        await LobbyService.Instance.RemovePlayerAsync(CurrentLobby.Id, AuthenticationService.Instance.PlayerId);
                    }
                }
            }
            catch
            {
                // Sessiz temizle
            }
            finally
            {
                CurrentLobby = null;
                ActiveRoomCode = string.Empty;
                ShutdownNetworkOnly();
                OnLobbyUpdated?.Invoke();
            }
        }

        public List<string> GetLobbyPlayerLabels()
        {
            List<string> list = new List<string>();
            if (CurrentLobby != null && CurrentLobby.Players != null)
            {
                for (int i = 0; i < CurrentLobby.Players.Count; i++)
                {
                    Player p = CurrentLobby.Players[i];
                    string pName = L.T($"Player {i + 1}", $"Oyuncu {i + 1}");
                    if (p.Data != null && p.Data.TryGetValue("name", out PlayerDataObject pdo) && !string.IsNullOrEmpty(pdo.Value))
                    {
                        pName = pdo.Value;
                    }
                    int colIdx = i % RoomSettings.PlayerColorPalette.Length;
                    if (p.Data != null && p.Data.TryGetValue("color", out PlayerDataObject cdo) && int.TryParse(cdo.Value, out int parsedC))
                        colIdx = Mathf.Abs(parsedC) % RoomSettings.PlayerColorPalette.Length;

                    string colName = RoomSettings.GetColorDisplayName(colIdx);
                    string teamTag = "";
                    if (RoomSettings.Instance != null && RoomSettings.Instance.IsTeamMode())
                    {
                        int tIdx = RoomSettings.Instance.GetDefaultTeamIdForPlayer(i);
                        if (p.Data != null && p.Data.TryGetValue("team", out PlayerDataObject tdo) && int.TryParse(tdo.Value, out int parsedT))
                            tIdx = Mathf.Clamp(parsedT, 0, Mathf.Max(0, RoomSettings.Instance.GetMaxTeamCount() - 1));
                        char letter = (char)('A' + tIdx);
                        teamTag = $" [{L.T("Team", "Takım")} {letter}]";
                    }

                    bool isLobbyHost = p.Id == CurrentLobby.HostId;
                    string hostTag = isLobbyHost ? $" ({L.T("Host", "Kurucu")})" : "";
                    list.Add($"{pName}{hostTag} — {colName}{teamTag}");
                }
            }
            else if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                int count = NetworkManager.Singleton.ConnectedClientsIds.Count;
                for (int i = 0; i < count; i++)
                {
                    list.Add(i == 0 ? L.T("Player 1 (Host)", "Oyuncu 1 (Kurucu)") : L.T($"Player {i + 1}", $"Oyuncu {i + 1}"));
                }
            }
            else
            {
                list.Add(L.T("Player 1 (Local / Offline)", "Oyuncu 1 (Yerel / Çevrimdışı)"));
            }

            return list;
        }

        private async Task SendHeartbeatSafeAsync()
        {
            if (CurrentLobby == null) return;
            try
            {
                await LobbyService.Instance.SendHeartbeatPingAsync(CurrentLobby.Id);
            }
            catch
            {
                // Yoksay
            }
        }

        private async Task PollLobbySafeAsync()
        {
            if (CurrentLobby == null) return;
            try
            {
                CurrentLobby = await LobbyService.Instance.GetLobbyAsync(CurrentLobby.Id);
                if (!IsHost && RoomSettings.Instance != null && CurrentLobby.Data != null)
                {
                    ApplyLobbyDataToSettings(CurrentLobby.Data, RoomSettings.Instance);
                }
                SyncLobbyPlayersToRoomSettings();
                OnLobbyUpdated?.Invoke();
            }
            catch
            {
                // Lobi kapanmış olabilir
            }
        }

        public void SyncLobbyPlayersToRoomSettings()
        {
            if (CurrentLobby == null || CurrentLobby.Players == null || RoomSettings.Instance == null) return;
            for (int i = 0; i < CurrentLobby.Players.Count && i < 8; i++)
            {
                Player p = CurrentLobby.Players[i];
                if (p.Data == null) continue;
                if (p.Data.TryGetValue("name", out PlayerDataObject ndo) && !string.IsNullOrWhiteSpace(ndo.Value))
                    RoomSettings.Instance.playerNames[i] = ndo.Value.Trim();
                if (p.Data.TryGetValue("color", out PlayerDataObject cdo) && int.TryParse(cdo.Value, out int colIdx))
                    RoomSettings.Instance.playerColorIndices[i] = Mathf.Abs(colIdx) % RoomSettings.PlayerColorPalette.Length;
                if (p.Data.TryGetValue("team", out PlayerDataObject tdo) && int.TryParse(tdo.Value, out int teamIdx))
                    RoomSettings.Instance.playerTeamIds[i] = Mathf.Max(0, teamIdx);
            }
        }

        public int GetLocalLobbyPlayerIndex()
        {
            if (CurrentLobby == null || CurrentLobby.Players == null || !AuthenticationService.Instance.IsSignedIn) return 0;
            string myId = AuthenticationService.Instance.PlayerId;
            for (int i = 0; i < CurrentLobby.Players.Count; i++)
            {
                if (CurrentLobby.Players[i].Id == myId) return i;
            }
            return 0;
        }

        public async Task<bool> UpdateLocalPlayerLobbyChoicesAsync(int colorIndex, int teamIndex)
        {
            int idx = GetLocalLobbyPlayerIndex();
            if (RoomSettings.Instance != null && idx >= 0 && idx < 8)
            {
                RoomSettings.Instance.playerColorIndices[idx] = Mathf.Abs(colorIndex) % RoomSettings.PlayerColorPalette.Length;
                RoomSettings.Instance.playerTeamIds[idx] = Mathf.Max(0, teamIndex);
            }
            OnLobbyUpdated?.Invoke();

            if (CurrentLobby == null || !AuthenticationService.Instance.IsSignedIn)
                return true;

            try
            {
                UpdatePlayerOptions opts = new UpdatePlayerOptions
                {
                    Data = new Dictionary<string, PlayerDataObject>
                    {
                        { "color", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, (Mathf.Abs(colorIndex) % RoomSettings.PlayerColorPalette.Length).ToString()) },
                        { "team", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, Mathf.Max(0, teamIndex).ToString()) }
                    }
                };
                CurrentLobby = await LobbyService.Instance.UpdatePlayerAsync(CurrentLobby.Id, AuthenticationService.Instance.PlayerId, opts);
                SyncLobbyPlayersToRoomSettings();
                OnLobbyUpdated?.Invoke();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OnlineSession] Failed to update player color/team: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> HostUpdateLobbyMapAsync(MapPreset preset)
        {
            if (RoomSettings.Instance != null)
            {
                RoomSettings.Instance.selectedMapPreset = preset;
            }
            OnLobbyUpdated?.Invoke();

            if (CurrentLobby == null || !IsHost || !AuthenticationService.Instance.IsSignedIn)
                return true;

            try
            {
                UpdateLobbyOptions opts = new UpdateLobbyOptions
                {
                    Data = new Dictionary<string, DataObject>
                    {
                        { "mapPreset", new DataObject(DataObject.VisibilityOptions.Member, ((int)preset).ToString()) }
                    }
                };
                CurrentLobby = await LobbyService.Instance.UpdateLobbyAsync(CurrentLobby.Id, opts);
                OnLobbyUpdated?.Invoke();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OnlineSession] Failed to update mapPreset in lobby: {ex.Message}");
                return false;
            }
        }

        private static Player CreatePlayerObject(string playerName)
        {
            string cleanName = string.IsNullOrWhiteSpace(playerName) ? "Commander" : playerName.Trim();
            return new Player
            {
                Data = new Dictionary<string, PlayerDataObject>
                {
                    { "name", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, cleanName) },
                    { "color", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, "0") },
                    { "team", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, "0") }
                }
            };
        }

        private static Dictionary<string, DataObject> BuildLobbyDataFromSettings(RoomSettings s, string relayCode)
        {
            return new Dictionary<string, DataObject>
            {
                { "relayCode", new DataObject(DataObject.VisibilityOptions.Member, relayCode) },
                { "maxPlayers", new DataObject(DataObject.VisibilityOptions.Member, s.maxPlayers.ToString()) },
                { "allianceMode", new DataObject(DataObject.VisibilityOptions.Member, ((int)s.allianceMode).ToString()) },
                { "allowBetrayal", new DataObject(DataObject.VisibilityOptions.Member, s.allowBetrayal ? "1" : "0") },
                { "elimOnCap", new DataObject(DataObject.VisibilityOptions.Member, s.eliminateOnCapitalLoss ? "1" : "0") },
                { "firstDayDuration", new DataObject(DataObject.VisibilityOptions.Member, s.firstDayDurationInSeconds.ToString()) },
                { "dayDuration", new DataObject(DataObject.VisibilityOptions.Member, s.dayDurationInSeconds.ToString()) },
                { "draftRegions", new DataObject(DataObject.VisibilityOptions.Member, s.regionsPerPlayerInDraft.ToString()) },
                { "mapPreset", new DataObject(DataObject.VisibilityOptions.Member, ((int)s.selectedMapPreset).ToString()) },
                { "startWood", new DataObject(DataObject.VisibilityOptions.Member, s.startingResources.wood.ToString()) },
                { "startFood", new DataObject(DataObject.VisibilityOptions.Member, s.startingResources.food.ToString()) },
                { "startStone", new DataObject(DataObject.VisibilityOptions.Member, s.startingResources.stone.ToString()) },
                { "startIron", new DataObject(DataObject.VisibilityOptions.Member, s.startingResources.iron.ToString()) },
                { "startGold", new DataObject(DataObject.VisibilityOptions.Member, s.startingResources.gold.ToString()) },
                { "startPop", new DataObject(DataObject.VisibilityOptions.Member, s.startingBasePopulation.ToString()) }
            };
        }

        private static void ApplyLobbyDataToSettings(Dictionary<string, DataObject> data, RoomSettings s)
        {
            if (data == null || s == null) return;
            s.maxPlayers = ReadInt(data, "maxPlayers", s.maxPlayers);
            s.allianceMode = (AllianceMode)ReadInt(data, "allianceMode", (int)s.allianceMode);
            s.allowBetrayal = ReadInt(data, "allowBetrayal", 0) == 1;
            s.eliminateOnCapitalLoss = ReadInt(data, "elimOnCap", 0) == 1;
            s.firstDayDurationInSeconds = ReadInt(data, "firstDayDuration", s.firstDayDurationInSeconds);
            s.dayDurationInSeconds = ReadInt(data, "dayDuration", s.dayDurationInSeconds);
            s.regionsPerPlayerInDraft = ReadInt(data, "draftRegions", s.regionsPerPlayerInDraft);
            s.selectedMapPreset = (MapPreset)Mathf.Clamp(ReadInt(data, "mapPreset", (int)s.selectedMapPreset), 0, 3);
            s.startingBasePopulation = ReadInt(data, "startPop", s.startingBasePopulation);
            s.startingResources = new ResourceBundle(
                ReadInt(data, "startWood", s.startingResources.wood),
                ReadInt(data, "startFood", s.startingResources.food),
                ReadInt(data, "startStone", s.startingResources.stone),
                ReadInt(data, "startIron", s.startingResources.iron),
                ReadInt(data, "startGold", s.startingResources.gold)
            );
        }

        private static int ReadInt(Dictionary<string, DataObject> data, string key, int fallback)
        {
            if (data.TryGetValue(key, out DataObject obj) && int.TryParse(obj.Value, out int val))
            {
                return val;
            }
            return fallback;
        }

        private void ShutdownNetworkOnly()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }
        }

        private void SetStatus(string msg)
        {
            StatusMessage = msg;
            OnStatusChanged?.Invoke(msg);
            Debug.Log($"[OnlineSession] {msg}");
        }
    }
}
