using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ConquerorOfDimension.Data;
using ConquerorOfDimension.Networking;
using ConquerorOfDimension.Simulation;
using ConquerorOfDimension.Visuals;

namespace ConquerorOfDimension.Managers
{
    [Serializable]
    public class PendingBattleOrder
    {
        public Army attackerArmy;
        public Fleet attackerFleet;
        public bool isNavalBattle;
        public Region targetRegion;
        public SettlementInstance targetSettlement;
        public MapWallEdgeSegment blockingWall;
    }

    public class GamePhaseManager : MonoBehaviour
    {
        public static GamePhaseManager Instance;

        [Header("Veri Kataloğu")]
        public GameCatalogSO catalog;

        [Header("Oyun Durumu")]
        [SerializeField] private GamePhase currentPhase = GamePhase.Draft;
        [SerializeField] private int currentDay = 1;
        [SerializeField] private float dayRemainingSeconds = 300f;
        [SerializeField] private float matchElapsedSeconds = 0f;
        [SerializeField] private int localPlayerId = 0;

        [Header("Başlangıç Yerleşim Durumu")]
        [SerializeField] private int initialPlacementPlayerIndex = 0;
        [SerializeField] private int initialPlacementStep = 0;

        [Header("Otomatik Kareli Defter Haritası ve UI")]
        [SerializeField] private bool useNotebookWorldMap = true;
        [SerializeField] private bool autoCreateNotebookUI = true;

        [Header("Sahne Referansları")]
        public List<Region> allRegions = new List<Region>();

        public List<PlayerState> Players { get; } = new List<PlayerState>();
        public Queue<PendingBattleOrder> PendingBattles { get; } = new Queue<PendingBattleOrder>();
        public BattleState ActiveBattle { get; private set; }

        public List<BattleHistoryEntry> BattleHistory { get; } = new List<BattleHistoryEntry>();
        public List<TreatyHistoryEntry> TreatyHistory { get; } = new List<TreatyHistoryEntry>();
        public List<DiplomaticProposal> PendingProposals { get; } = new List<DiplomaticProposal>();
        public List<ActiveTributeTreaty> ActiveTributeTreaties { get; } = new List<ActiveTributeTreaty>();
        public List<ActiveCeasefireEntry> ActiveCeasefires { get; } = new List<ActiveCeasefireEntry>();
        public LiveTreatySession ActiveNegotiation { get; private set; }

        public GamePhase CurrentPhase => currentPhase;
        public int CurrentDay => currentDay;
        public float DayRemainingSeconds => dayRemainingSeconds;
        public float MatchElapsedSeconds => matchElapsedSeconds;
        public int LocalPlayerId => localPlayerId;
        public int InitialPlacementPlayerId => initialPlacementPlayerIndex;
        public SettlementType CurrentRequiredInitialSettlement =>
            initialPlacementStep == 0 ? SettlementType.Capital : SettlementType.Village;

        public event Action<GamePhase> OnPhaseChanged;
        public event Action<int> OnDayChanged;
        public event Action<int, SettlementType> OnInitialPlacementTurnChanged;
        public event Action OnWorldStateChanged;
        public event Action<BattleState, BattleStepReport> OnBattleStepExecuted;
        public event Action<BattleState> OnBattleCompleted;
        public event Action<BattleHistoryEntry> OnPostBattleReportReady;
        public event Action<int, int> OnMilitaryAccessDeniedPrompt;
        public event Action<PlayerState> OnPlayerDefeated;
        public event Action<int> OnGameOver;
        public event Action OnLast15SecondsWarning;
        public event Action<BattleState, float> OnBattleConfirmationTick;
        public event Action<LiveTreatySession> OnNegotiationUpdated;

        public int WinnerPlayerId { get; private set; } = -1;

        private Coroutine battleRoutine;
        private bool last15SecWarned = false;
        private UnitDefinitionSO runtimeMilitiaDef;
        private bool battleConfirmedAttacker = false;
        private bool battleConfirmedDefender = false;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else
            {
                Destroy(gameObject);
                return;
            }

            InitializePlayersAndRegions();
        }

        private void Start()
        {
            if (FindObjectOfType<NetworkGameBridge>() == null)
            {
                gameObject.AddComponent<NetworkGameBridge>();
            }

            if (autoCreateNotebookUI)
            {
                EnsureRuntimeUIComponents();
            }
            SyncLocalResourceUI();
        }

        private void EnsureRuntimeUIComponents()
        {
            if (FindObjectOfType<ConquerorOfDimension.UI.GameHUDController>() == null)
            {
                gameObject.AddComponent<ConquerorOfDimension.UI.GameHUDController>();
            }
            if (FindObjectOfType<ConquerorOfDimension.UI.RegionGridUIManager>() == null)
            {
                gameObject.AddComponent<ConquerorOfDimension.UI.RegionGridUIManager>();
            }
            if (FindObjectOfType<ConquerorOfDimension.UI.InGameChatManager>() == null)
            {
                gameObject.AddComponent<ConquerorOfDimension.UI.InGameChatManager>();
            }
            if (FindObjectOfType<ConquerorOfDimension.UI.LiveDiplomacyModalUI>() == null)
            {
                gameObject.AddComponent<ConquerorOfDimension.UI.LiveDiplomacyModalUI>();
            }
            if (RoomSettings.Instance != null && RoomSettings.Instance.isTutorialMode &&
                FindObjectOfType<ConquerorOfDimension.UI.TutorialManager>() == null)
            {
                gameObject.AddComponent<ConquerorOfDimension.UI.TutorialManager>();
            }
        }

        public void GrantBonusResources(int playerId, ResourceBundle bonus)
        {
            PlayerState ps = GetPlayer(playerId);
            if (ps == null) return;
            ps.resources.Add(bonus);
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
        }

        private void Update()
        {
            if (currentPhase != GamePhase.GameOver)
            {
                matchElapsedSeconds += Time.deltaTime;
            }

            if (currentPhase != GamePhase.Planning) return;

            dayRemainingSeconds -= Time.deltaTime;
            if (!last15SecWarned && dayRemainingSeconds <= 15f && dayRemainingSeconds > 0f)
            {
                last15SecWarned = true;
                OnLast15SecondsWarning?.Invoke();
            }

            if (dayRemainingSeconds <= 0f)
            {
                dayRemainingSeconds = 0f;
                if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsClientOnly)
                {
                    return;
                }
                NetworkGameBridge.Instance?.HostBroadcastEndPlanning();
                ExecuteEndPlanningAuthoritative();
            }
        }

        public void InitializePlayersAndRegions()
        {
            Players.Clear();
            BattleHistory.Clear();
            TreatyHistory.Clear();
            PendingProposals.Clear();
            ActiveTributeTreaties.Clear();
            ActiveCeasefires.Clear();
            ActiveNegotiation = null;

            int playerCount = 4;
            ResourceBundle startResources = new ResourceBundle(300, 300, 150, 0, 50);

            if (RoomSettings.Instance != null)
            {
                playerCount = Mathf.Clamp(RoomSettings.Instance.maxPlayers, 2, 8);
                startResources = RoomSettings.Instance.startingResources;
            }

            if (OnlineSessionManager.Instance != null)
            {
                OnlineSessionManager.Instance.SyncLobbyPlayersToRoomSettings();
            }

            // Her yerleşke kendi yerel nüfusunu taşır; Başkent kurulduğunda 2 hazır ev (10 nüfus) ile başlar, köyler 0 nüfusla başlar.
            for (int i = 0; i < playerCount; i++)
            {
                int teamId = RoomSettings.Instance != null ? RoomSettings.Instance.GetTeamIdForPlayer(i) : i;
                string pName = RoomSettings.Instance != null ? RoomSettings.Instance.GetPlayerName(i) : $"Player {i + 1}";
                Players.Add(new PlayerState(i, teamId, pName, startResources, 0));
            }

            if (useNotebookWorldMap)
            {
                NotebookMapBuilder.EnsureNotebookMap(this);
            }
            else if (allRegions.Count == 0)
            {
                allRegions.AddRange(FindObjectsOfType<Region>(true));
            }

            EnsureRuntimeExtraBuildingsInCatalog();
            SetPhase(GamePhase.Draft);
        }

        private void EnsureRuntimeExtraBuildingsInCatalog()
        {
            if (catalog == null || catalog.buildings == null) return;

            // Meclis Binası ve eski tekli dönüşüm localarını kaldır
            catalog.buildings.RemoveAll(b => b != null && (
                b.buildingId == "council_hall" ||
                b.buildingId == "wood_guild" ||
                b.buildingId == "stone_guild" ||
                b.buildingId == "food_guild" ||
                b.buildingId == "iron_guild" ||
                b.buildingId == "gold_guild"));

            if (!catalog.buildings.Exists(b => b != null && b.buildingId == "trade_guild"))
            {
                BuildingDefinitionSO tradeGuild = ScriptableObject.CreateInstance<BuildingDefinitionSO>();
                tradeGuild.buildingId = "trade_guild";
                tradeGuild.displayName = "Ticaret Locası";
                tradeGuild.category = BuildingCategory.Political;
                tradeGuild.buildCost = new ResourceBundle(100, 0, 0, 0, 20);
                tradeGuild.unlocksTrade = true;
                catalog.buildings.Add(tradeGuild);
            }

            if (!catalog.buildings.Exists(b => b != null && b.buildingId == "captain_guild"))
            {
                BuildingDefinitionSO capGuild = ScriptableObject.CreateInstance<BuildingDefinitionSO>();
                capGuild.buildingId = "captain_guild";
                capGuild.displayName = "Kaptan Locası";
                capGuild.category = BuildingCategory.Political;
                capGuild.buildCost = new ResourceBundle(100, 0, 0, 0, 20);
                catalog.buildings.Add(capGuild);
            }

            if (!catalog.buildings.Exists(b => b != null && b.buildingId == "timber_camp"))
            {
                BuildingDefinitionSO timberCamp = ScriptableObject.CreateInstance<BuildingDefinitionSO>();
                timberCamp.buildingId = "timber_camp";
                timberCamp.displayName = "Kereste Kampı";
                timberCamp.category = BuildingCategory.Economy;
                timberCamp.buildCost = new ResourceBundle(340, 0, 0, 100, 0);
                timberCamp.requiredWorkers = 5;
                timberCamp.dailyIncome = new ResourceBundle(300, 0, 0, 0, 0);
                catalog.buildings.Add(timberCamp);
            }
        }

        public void SetLocalPlayerId(int playerId)
        {
            if (playerId < 0 || playerId >= Players.Count) return;
            localPlayerId = playerId;
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
        }

        public PlayerState GetPlayer(int playerId)
        {
            for (int i = 0; i < Players.Count; i++)
            {
                if (Players[i].playerId == playerId) return Players[i];
            }
            return null;
        }

        public PlayerState GetLocalPlayer() => GetPlayer(localPlayerId);

        public string GetPlayerDisplayName(int playerId)
        {
            PlayerState p = GetPlayer(playerId);
            if (p != null && !string.IsNullOrWhiteSpace(p.displayName))
                return p.displayName;
            if (RoomSettings.Instance != null)
                return RoomSettings.Instance.GetPlayerName(playerId);
            return L.T($"Player {playerId + 1}", $"Oyuncu {playerId + 1}");
        }

        public Color GetPlayerColor(int playerId)
        {
            if (DraftManager.Instance != null)
                return DraftManager.Instance.GetPlayerColor(playerId);
            if (RoomSettings.Instance != null)
                return RoomSettings.Instance.GetPlayerColor(playerId);
            return Color.white;
        }

        public string GetColoredPlayerName(int playerId)
        {
            string hex = ColorUtility.ToHtmlStringRGB(GetPlayerColor(playerId));
            return $"<color=#{hex}><b>{GetPlayerDisplayName(playerId)}</b></color>";
        }

        public UnitDefinitionSO GetOrCreateMilitiaDefinition()
        {
            if (runtimeMilitiaDef != null) return runtimeMilitiaDef;
            if (catalog != null && catalog.units != null)
            {
                for (int i = 0; i < catalog.units.Count; i++)
                {
                    if (catalog.units[i] != null && catalog.units[i].unitId == "militia")
                    {
                        runtimeMilitiaDef = catalog.units[i];
                        return runtimeMilitiaDef;
                    }
                }
            }

            runtimeMilitiaDef = ScriptableObject.CreateInstance<UnitDefinitionSO>();
            runtimeMilitiaDef.unitId = "militia";
            runtimeMilitiaDef.displayName = "Milis";
            runtimeMilitiaDef.unitClass = UnitClass.Infantry;
            runtimeMilitiaDef.roleTag = UnitRoleTag.Swordsman;
            runtimeMilitiaDef.maxHealth = 50;
            runtimeMilitiaDef.baseDamage = 10;
            runtimeMilitiaDef.range = 1;
            runtimeMilitiaDef.buildCost = SettlementInstance.MilitiaCost;
            return runtimeMilitiaDef;
        }

        public Region GetRegionById(string regionId)
        {
            for (int i = 0; i < allRegions.Count; i++)
            {
                if (allRegions[i] != null && allRegions[i].regionId == regionId)
                    return allRegions[i];
            }
            return null;
        }

        public SettlementInstance FindSettlementById(string settlementId)
        {
            if (string.IsNullOrEmpty(settlementId)) return null;
            for (int p = 0; p < Players.Count; p++)
            {
                for (int s = 0; s < Players[p].settlements.Count; s++)
                {
                    if (Players[p].settlements[s].settlementId == settlementId)
                        return Players[p].settlements[s];
                }
            }
            return null;
        }

        public Army FindArmyById(int playerId, string armyId)
        {
            PlayerState p = GetPlayer(playerId);
            if (p == null) return null;
            for (int i = 0; i < p.armies.Count; i++)
            {
                if (p.armies[i].armyId == armyId) return p.armies[i];
            }
            return null;
        }

        public List<Region> GetRegionsOwnedBy(int playerId)
        {
            List<Region> owned = new List<Region>();
            for (int i = 0; i < allRegions.Count; i++)
            {
                if (allRegions[i] != null && allRegions[i].ownerPlayerID == playerId)
                    owned.Add(allRegions[i]);
            }
            return owned;
        }

        public List<IncomingAttackWarning> GetIncomingAttackWarningsForPlayer(int defenderPlayerId)
        {
            List<IncomingAttackWarning> warnings = new List<IncomingAttackWarning>();
            PlayerState defender = GetPlayer(defenderPlayerId);
            if (defender == null) return warnings;

            for (int p = 0; p < Players.Count; p++)
            {
                PlayerState attacker = Players[p];
                if (attacker == null || attacker.playerId == defenderPlayerId) continue;
                if (attacker.IsAlliedWith(defender) || attacker.HasCeasefireWith(defender)) continue;

                for (int a = 0; a < attacker.armies.Count; a++)
                {
                    Army army = attacker.armies[a];
                    if (!army.isMarching || !army.HasAliveUnits()) continue;

                    Region target = GetRegionById(army.targetRegionId);
                    if (target != null && target.ownerPlayerID == defenderPlayerId && target.Settlements.Count > 0)
                    {
                        warnings.Add(new IncomingAttackWarning
                        {
                            armyId = army.armyId,
                            attackerPlayerId = attacker.playerId,
                            defenderPlayerId = defenderPlayerId,
                            targetRegionId = target.regionId,
                            targetRegionName = target.regionName,
                            estimatedTroops = army.GetTotalSoldierCount(),
                            remainingDays = army.remainingTravelDays
                        });
                    }
                }
            }

            return warnings;
        }

        public void OnDraftCompleted()
        {
            initialPlacementPlayerIndex = 0;
            initialPlacementStep = 0;
            if (NetworkGameBridge.Instance == null || !NetworkGameBridge.Instance.IsOnline)
            {
                localPlayerId = 0;
            }
            SetPhase(GamePhase.InitialPlacement);
            OnInitialPlacementTurnChanged?.Invoke(initialPlacementPlayerIndex, CurrentRequiredInitialSettlement);
            OnWorldStateChanged?.Invoke();
        }

        public bool TryPlaceInitialSettlementOnWorld(int gx, int gy, out SettlementInstance created, out Region placedRegion, out string reason)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                created = null;
                placedRegion = null;
                if (localPlayerId != initialPlacementPlayerIndex)
                {
                    reason = L.T($"Wait for Player {initialPlacementPlayerIndex + 1}!", $"Sıra Oyuncu {initialPlacementPlayerIndex + 1}'de!");
                    return false;
                }
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.PlaceInitial,
                    playerId = localPlayerId,
                    intArg1 = gx,
                    intArg2 = gy
                });
                reason = string.Empty;
                return true;
            }

            return ExecutePlaceInitialAuthoritative(gx, gy, out created, out placedRegion, out reason);
        }

        public bool ExecutePlaceInitialAuthoritative(int gx, int gy, out SettlementInstance created, out Region placedRegion, out string reason)
        {
            created = null;
            placedRegion = null;

            if (currentPhase != GamePhase.InitialPlacement)
            {
                reason = L.T("Not in initial placement phase.", "Başlangıç yerleşim fazında değil.");
                return false;
            }

            if (catalog == null || NotebookMapBuilder.Instance?.GridMap == null)
            {
                reason = L.T("Catalog or WorldGridMap missing!", "Katalog veya harita eksik!");
                return false;
            }

            SettlementType requiredType = CurrentRequiredInitialSettlement;
            SettlementDefinitionSO def = catalog.GetSettlement(requiredType);
            if (def == null)
            {
                reason = L.T("Settlement definition missing.", "Yerleşke tanımı bulunamadı.");
                return false;
            }

            WorldGridMap grid = NotebookMapBuilder.Instance.GridMap;
            string settlementId = $"set_{initialPlacementPlayerIndex}_{requiredType}_{gx}_{gy}";
            created = grid.PlaceSettlement(def, gx, gy, initialPlacementPlayerIndex, settlementId, out placedRegion, out reason);
            if (created == null) return false;

            PlayerState player = GetPlayer(initialPlacementPlayerIndex);
            player?.settlements.Add(created);

            // Başkent başlangıçta 2 hazır ev ile (10 yerel nüfus) kurulur; köy ise 0 ev / 0 nüfus ile başlar
            if (requiredType == SettlementType.Capital)
            {
                BuildingDefinitionSO houseDef = catalog.GetBuilding("house");
                if (houseDef != null)
                {
                    created.AddBuilding(houseDef);
                    created.AddBuilding(houseDef);
                }
            }

            Color pColor = DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(initialPlacementPlayerIndex) : Color.black;
            NotebookMapBuilder.Instance.CreateOrUpdateSettlementVisual(created, pColor);

            if (initialPlacementStep == 0) initialPlacementStep = 1;
            else
            {
                initialPlacementStep = 0;
                initialPlacementPlayerIndex++;
            }

            if (initialPlacementPlayerIndex >= Players.Count)
            {
                if (NetworkGameBridge.Instance == null || !NetworkGameBridge.Instance.IsOnline) localPlayerId = 0;
                StartPlanningPhase();
            }
            else
            {
                if (NetworkGameBridge.Instance == null || !NetworkGameBridge.Instance.IsOnline) localPlayerId = initialPlacementPlayerIndex;
                SyncLocalResourceUI();
                OnInitialPlacementTurnChanged?.Invoke(initialPlacementPlayerIndex, CurrentRequiredInitialSettlement);
            }

            OnWorldStateChanged?.Invoke();
            return true;
        }

        public void AutoPlaceRemainingInitialSettlements()
        {
            if (currentPhase != GamePhase.InitialPlacement || catalog == null || NotebookMapBuilder.Instance?.GridMap == null) return;

            WorldGridMap grid = NotebookMapBuilder.Instance.GridMap;
            int safety = 0;
            while (currentPhase == GamePhase.InitialPlacement && safety < 100)
            {
                safety++;
                SettlementDefinitionSO def = catalog.GetSettlement(CurrentRequiredInitialSettlement);
                bool placedAny = false;

                if (def != null)
                {
                    for (int y = 0; y < grid.height && !placedAny; y++)
                    {
                        for (int x = 0; x < grid.width && !placedAny; x++)
                        {
                            if (grid.CanPlaceSettlement(def, x, y, initialPlacementPlayerIndex, out _, out _, out _, out _))
                            {
                                placedAny = ExecutePlaceInitialAuthoritative(x, y, out _, out _, out _);
                            }
                        }
                    }
                }

                if (!placedAny) break;
            }
        }

        public bool TryBuildSettlementOnWorld(SettlementType type, int gx, int gy, out SettlementInstance created, out Region placedRegion, out string reason)
        {
            return TryBuildSettlementOnWorld(type, gx, gy, false, out created, out placedRegion, out reason);
        }

        public bool TryBuildSettlementOnWorld(SettlementType type, int gx, int gy, bool rotated, out SettlementInstance created, out Region placedRegion, out string reason)
        {
            created = null;
            placedRegion = null;

            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.BuildSettlement,
                    playerId = localPlayerId,
                    intArg1 = gx,
                    intArg2 = gy,
                    intArg3 = (int)type,
                    floatArg = rotated ? 1f : 0f
                });
                reason = string.Empty;
                created = FindSettlementById($"set_{localPlayerId}_{type}_{gx}_{gy}");
                return true;
            }

            return ExecuteBuildSettlementAuthoritative(localPlayerId, type, gx, gy, rotated, out created, out placedRegion, out reason);
        }

        public bool ExecuteBuildSettlementAuthoritative(int playerId, SettlementType type, int gx, int gy, out SettlementInstance created, out Region placedRegion, out string reason)
        {
            return ExecuteBuildSettlementAuthoritative(playerId, type, gx, gy, false, out created, out placedRegion, out reason);
        }

        public bool ExecuteBuildSettlementAuthoritative(int playerId, SettlementType type, int gx, int gy, bool rotated, out SettlementInstance created, out Region placedRegion, out string reason)
        {
            created = null;
            placedRegion = null;

            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Settlements can only be built in Planning phase.", "Yerleşke yalnızca Planlama fazında inşa edilebilir.");
                return false;
            }

            PlayerState player = GetPlayer(playerId);
            SettlementDefinitionSO def = catalog?.GetSettlement(type);
            if (player == null || def == null || !def.canBeBuiltManually || NotebookMapBuilder.Instance?.GridMap == null)
            {
                reason = L.T("Cannot construct settlement.", "Yerleşke kurulamaz.");
                return false;
            }

            if (!player.resources.CanAfford(def.buildCost))
            {
                reason = L.T($"Insufficient resources for {L.Name(type.ToString(), def.displayName)}.", $"{def.displayName} için kaynak yetersiz.");
                return false;
            }

            string id = $"set_{playerId}_{type}_{gx}_{gy}";
            created = NotebookMapBuilder.Instance.GridMap.PlaceSettlement(def, gx, gy, playerId, id, rotated, out placedRegion, out reason);
            if (created == null) return false;

            player.resources.TrySpend(def.buildCost);
            player.settlements.Add(created);

            Color pColor = DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(playerId) : Color.black;
            NotebookMapBuilder.Instance.CreateOrUpdateSettlementVisual(created, pColor);

            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public bool TryConstructBuilding(SettlementInstance settlement, BuildingDefinitionSO building, out string reason)
        {
            if (settlement == null || building == null)
            {
                reason = L.T("Invalid building request.", "Geçersiz bina isteği.");
                return false;
            }

            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Buildings can only be constructed in Planning phase.", "Bina yalnızca Planlama fazında inşa edilebilir.");
                return false;
            }

            PlayerState localP = GetPlayer(localPlayerId);
            if (localP == null)
            {
                reason = L.T("Player not found.", "Oyuncu bulunamadı.");
                return false;
            }
            if (!localP.CanConstructBuilding(settlement, building, out reason))
            {
                return false;
            }

            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.BuildBuilding,
                    playerId = localPlayerId,
                    settlementId = settlement.settlementId,
                    strArg = building.buildingId
                });
                reason = string.Empty;
                return true;
            }

            return ExecuteConstructBuildingAuthoritative(localPlayerId, settlement, building, out reason);
        }

        public bool ExecuteConstructBuildingAuthoritative(int playerId, SettlementInstance settlement, BuildingDefinitionSO building, out string reason)
        {
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Buildings can only be constructed in Planning phase.", "Bina yalnızca Planlama fazında inşa edilebilir.");
                return false;
            }

            PlayerState player = GetPlayer(playerId);
            if (player == null || settlement == null || building == null)
            {
                reason = L.T("Invalid building target.", "Geçersiz bina hedefi.");
                return false;
            }

            if (!player.TryConstructBuilding(settlement, building, out reason)) return false;

            if (building.buildingId == "fishing_boat" || building.buildingId == "fishing_ship" || building.buildingId == "whaling_ship")
            {
                RefreshAllMapShipVisuals();
            }

            RefreshSettlementVisual(settlement);
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public bool TryRecruitUnits(SettlementInstance settlement, UnitDefinitionSO unit, int count, out string reason)
        {
            if (settlement == null || unit == null)
            {
                reason = L.T("Invalid unit request.", "Geçersiz asker isteği.");
                return false;
            }

            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Units can only be recruited in Planning phase.", "Asker yalnızca Planlama fazında üretilebilir.");
                return false;
            }

            PlayerState localP = GetPlayer(localPlayerId);
            if (localP == null)
            {
                reason = L.T("Player not found.", "Oyuncu bulunamadı.");
                return false;
            }
            if (!localP.CanRecruitUnits(settlement, unit, count, out reason))
            {
                return false;
            }

            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.RecruitUnits,
                    playerId = localPlayerId,
                    settlementId = settlement.settlementId,
                    strArg = unit.unitId,
                    intArg1 = count
                });
                reason = string.Empty;
                return true;
            }

            return ExecuteRecruitUnitsAuthoritative(localPlayerId, settlement, unit, count, out reason);
        }

        public bool TrySetDailyMilitiaProduction(SettlementInstance settlement, int newAmount, out string reason)
        {
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Militia production can only be adjusted in Planning phase.", "Milis üretimi yalnızca Planlama fazında ayarlanabilir.");
                return false;
            }
            if (settlement == null || settlement.ownerPlayerId != localPlayerId)
            {
                reason = L.T("You do not own this settlement.", "Bu yerleşke size ait değil.");
                return false;
            }
            if (!settlement.CanProduceMilitia())
            {
                reason = L.T("Militia can only be produced in Capital, City, or Fortress.", "Milis sadece Başkent, Şehir ve Kale'de üretilebilir.");
                return false;
            }

            settlement.dailyMilitiaProduction = Mathf.Clamp(newAmount, 0, 20);
            reason = string.Empty;
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public bool ExecuteRecruitUnitsAuthoritative(int playerId, SettlementInstance settlement, UnitDefinitionSO unit, int count, out string reason)
        {
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Units can only be recruited in Planning phase.", "Asker yalnızca Planlama fazında üretilebilir.");
                return false;
            }

            PlayerState player = GetPlayer(playerId);
            if (player == null)
            {
                reason = L.T("Player not found.", "Oyuncu bulunamadı.");
                return false;
            }
            if (!player.TryRecruitUnits(settlement, unit, count, out reason)) return false;

            RefreshSettlementVisual(settlement);
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public bool TryBuildWall(SettlementInstance settlement, WallDefinitionSO wallDef, out string reason)
        {
            if (settlement == null || wallDef == null)
            {
                reason = L.T("Invalid wall request.", "Geçersiz sur isteği.");
                return false;
            }

            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.BuildWall,
                    playerId = localPlayerId,
                    settlementId = settlement.settlementId,
                    intArg1 = (int)wallDef.wallType
                });
                reason = string.Empty;
                return true;
            }

            return ExecuteBuildWallAuthoritative(localPlayerId, settlement, wallDef, out reason);
        }

        public bool ExecuteBuildWallAuthoritative(int playerId, SettlementInstance settlement, WallDefinitionSO wallDef, out string reason)
        {
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Walls can only be built in Planning phase.", "Sur yalnızca Planlama fazında inşa edilebilir.");
                return false;
            }

            PlayerState player = GetPlayer(playerId);
            if (player == null || settlement == null || settlement.ownerPlayerId != player.playerId || wallDef == null)
            {
                reason = L.T("Invalid wall request.", "Geçersiz sur inşa isteği.");
                return false;
            }

            if (!player.resources.TrySpend(wallDef.buildCost))
            {
                reason = L.T("Insufficient resources for wall.", "Sur için kaynak yetersiz.");
                return false;
            }

            int idx = settlement.walls.Count;
            settlement.AddWall(wallDef, new Vector2Int(idx, 0), new Vector2Int(idx + wallDef.gridLengthUnits, 0));
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        // ==================== HARİTA KÖPRÜ (1x4) VE ÇİZGİ SUR / KAPI İNŞASI ====================

        public static readonly ResourceBundle BridgeCost = new ResourceBundle(450, 0, 0, 50, 0);

        public bool TryBuildBridge(int gx, int gy, bool horizontal, out string reason)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.BuildBridge,
                    playerId = localPlayerId,
                    intArg1 = gx,
                    intArg2 = gy,
                    intArg3 = horizontal ? 1 : 0
                });
                reason = string.Empty;
                return true;
            }
            return ExecuteBuildBridgeAuthoritative(localPlayerId, gx, gy, horizontal, out reason);
        }

        public bool ExecuteBuildBridgeAuthoritative(int playerId, int gx, int gy, bool horizontal, out string reason)
        {
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Bridges can only be built in Planning phase.", "Köprü yalnızca Planlama fazında inşa edilebilir.");
                return false;
            }

            PlayerState player = GetPlayer(playerId);
            WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
            if (player == null || grid == null)
            {
                reason = L.T("Map or player missing.", "Harita veya oyuncu eksik.");
                return false;
            }

            if (!player.resources.CanAfford(BridgeCost))
            {
                reason = L.T("Bridge requires 450 Wood and 50 Iron.", "Köprü için 450 Odun ve 50 Demir gerekli.");
                return false;
            }

            string id = $"brg_{playerId}_{gx}_{gy}_{(horizontal ? 'H' : 'V')}";
            MapBridgeInstance bridge = grid.PlaceBridge(gx, gy, horizontal, playerId, id, out reason);
            if (bridge == null) return false;

            player.resources.TrySpend(BridgeCost);
            Color pColor = DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(playerId) : Color.black;
            NotebookMapBuilder.Instance.CreateOrUpdateBridgeVisual(bridge, pColor);

            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryBuildMapWall(WallDefinitionSO wallDef, int startX, int startY, EdgeOrientation dir, out string reason)
        {
            if (wallDef == null)
            {
                reason = L.T("Invalid wall definition.", "Geçersiz sur tanımı.");
                return false;
            }

            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.BuildMapWall,
                    playerId = localPlayerId,
                    intArg1 = startX,
                    intArg2 = startY,
                    intArg3 = (int)wallDef.wallType,
                    floatArg = (float)dir
                });
                reason = string.Empty;
                return true;
            }
            return ExecuteBuildMapWallAuthoritative(localPlayerId, wallDef, startX, startY, dir, out reason);
        }

        public bool TryDestroyBuilding(SettlementInstance settlement, string buildingId, out ResourceBundle refunded, out string reason)
        {
            refunded = default;
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Buildings can only be demolished in Planning phase.", "Binalar yalnızca Planlama fazında silinebilir.");
                return false;
            }

            PlayerState player = GetPlayer(localPlayerId);
            if (player == null || settlement == null || settlement.ownerPlayerId != localPlayerId)
            {
                reason = L.T("You do not own this settlement.", "Bu yerleşke size ait değil.");
                return false;
            }

            int idx = -1;
            for (int i = settlement.buildings.Count - 1; i >= 0; i--)
            {
                if (settlement.buildings[i] != null && settlement.buildings[i].buildingId == buildingId)
                {
                    idx = i;
                    break;
                }
            }

            if (idx < 0 || !settlement.RemoveBuildingAt(idx, out BuildingDefinitionSO removed))
            {
                reason = L.T("Building not found.", "Bina bulunamadı.");
                return false;
            }

            refunded = removed.buildCost.GetHalfRefundRoundedDownTo5();
            player.resources.Add(refunded);
            RefreshSettlementVisual(settlement);
            RefreshAllMapShipVisuals();
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryDestroyMapWall(string wallId, out ResourceBundle refunded, out string reason)
        {
            refunded = default;
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Walls can only be demolished in Planning phase.", "Duvarlar yalnızca Planlama fazında yıkılabilir.");
                return false;
            }

            PlayerState player = GetPlayer(localPlayerId);
            WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
            if (player == null || grid == null || string.IsNullOrEmpty(wallId))
            {
                reason = L.T("Wall not found.", "Duvar bulunamadı.");
                return false;
            }

            int idx = grid.mapWallEdges.FindIndex(w => w != null && w.wallId == wallId);
            if (idx < 0)
            {
                reason = L.T("Wall not found.", "Duvar bulunamadı.");
                return false;
            }

            MapWallEdgeSegment seg = grid.mapWallEdges[idx];
            if (seg.ownerPlayerId != localPlayerId)
            {
                reason = L.T("You do not own this wall.", "Bu duvar size ait değil.");
                return false;
            }

            refunded = seg.definition != null ? seg.definition.buildCost.GetHalfRefundRoundedDownTo5() : default;
            player.resources.Add(refunded);
            grid.mapWallEdges.RemoveAt(idx);
            NotebookMapBuilder.Instance.RemoveMapWallVisual(wallId);
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool ExecuteBuildMapWallAuthoritative(int playerId, WallDefinitionSO wallDef, int startX, int startY, EdgeOrientation dir, out string reason)
        {
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Walls and gates can only be placed in Planning phase.", "Sur ve kapılar yalnızca Planlama fazında yerleştirilebilir.");
                return false;
            }

            PlayerState player = GetPlayer(playerId);
            WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
            if (player == null || grid == null || wallDef == null)
            {
                reason = L.T("Invalid map wall request.", "Geçersiz harita sur isteği.");
                return false;
            }

            if (!player.resources.CanAfford(wallDef.buildCost))
            {
                reason = L.T("Insufficient resources for wall/gate.", "Sur veya kapı için kaynak yetersiz.");
                return false;
            }

            List<string> prevIds = new List<string>();
            for (int i = 0; i < grid.mapWallEdges.Count; i++) prevIds.Add(grid.mapWallEdges[i].wallId);

            string id = $"mwall_{playerId}_{wallDef.wallType}_{startX}_{startY}_{(int)dir}_{grid.mapWallEdges.Count}";
            MapWallEdgeSegment seg = grid.PlaceMapWall(wallDef, startX, startY, dir, playerId, id, out reason);
            if (seg == null) return false;

            player.resources.TrySpend(wallDef.buildCost);

            for (int i = 0; i < prevIds.Count; i++)
            {
                if (!grid.mapWallEdges.Exists(w => w.wallId == prevIds[i]))
                {
                    NotebookMapBuilder.Instance.RemoveMapWallVisual(prevIds[i]);
                }
            }
            Color pColor = DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(playerId) : Color.black;
            NotebookMapBuilder.Instance.CreateOrUpdateMapWallVisual(seg, pColor);

            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryBuildShip(ShipDefinitionSO shipDef, out string reason, SettlementInstance preferredHarbor = null)
        {
            if (shipDef == null)
            {
                reason = L.T("Invalid ship.", "Geçersiz gemi.");
                return false;
            }

            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.BuildShip,
                    playerId = localPlayerId,
                    intArg1 = (int)shipDef.shipType,
                    settlementId = preferredHarbor != null ? preferredHarbor.settlementId : string.Empty
                });
                reason = string.Empty;
                return true;
            }

            return ExecuteBuildShipAuthoritative(localPlayerId, shipDef, out reason, preferredHarbor);
        }

        public bool ExecuteBuildShipAuthoritative(int playerId, ShipDefinitionSO shipDef, out string reason, SettlementInstance preferredHarbor = null)
        {
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Ships can only be built in Planning phase.", "Gemiler yalnızca Planlama fazında yapılabilir.");
                return false;
            }

            PlayerState player = GetPlayer(playerId);
            if (player == null)
            {
                reason = L.T("Player not found.", "Oyuncu bulunamadı.");
                return false;
            }
            if (!player.TryBuildShip(shipDef, catalog, out reason, preferredHarbor)) return false;

            RefreshAllMapShipVisuals();
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            return true;
        }

        private void RefreshAllMapShipVisuals()
        {
            if (NotebookMapBuilder.Instance == null) return;
            NotebookMapBuilder.Instance.RefreshPlayerShips(Players, pid =>
                DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(pid) : Color.white);
        }

        public bool TryRecruitCommander(out string reason)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.RecruitCommander,
                    playerId = localPlayerId
                });
                reason = string.Empty;
                return true;
            }
            return ExecuteRecruitCommanderAuthoritative(localPlayerId, out reason);
        }

        public bool ExecuteRecruitCommanderAuthoritative(int playerId, out string reason)
        {
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Commanders can only be hired in Planning phase.", "Komutan yalnızca Planlama fazında alınabilir.");
                return false;
            }

            PlayerState player = GetPlayer(playerId);
            if (player == null)
            {
                reason = L.T("Player not found.", "Oyuncu bulunamadı.");
                return false;
            }
            if (!player.TryRecruitCommander(50, out reason)) return false;

            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public bool TryRecruitCaptain(out string reason)
        {
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Captains can only be hired in Planning phase.", "Kaptan yalnızca Planlama fazında alınabilir.");
                return false;
            }
            PlayerState player = GetPlayer(localPlayerId);
            if (player == null)
            {
                reason = L.T("Player not found.", "Oyuncu bulunamadı.");
                return false;
            }
            if (!player.TryRecruitCaptain(50, out reason)) return false;
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public bool TryDispatchFleetAttack(Fleet fleet, SettlementInstance targetHarbor, out string reason)
        {
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Fleets can only sail in Planning phase.", "Donanma yalnızca Planlama fazında sefere çıkabilir.");
                return false;
            }
            PlayerState player = GetPlayer(localPlayerId);
            if (player == null || fleet == null || fleet.ownerPlayerId != localPlayerId || !fleet.HasAliveShips() || fleet.isSailing)
            {
                reason = L.T("Invalid or already sailing fleet.", "Geçersiz veya zaten seferde olan donanma.");
                return false;
            }
            if (targetHarbor == null || targetHarbor.definition == null || targetHarbor.definition.settlementType != SettlementType.Harbor)
            {
                reason = L.T("Select an enemy Harbor!", "Saldırmak için düşman bir Liman seçin!");
                return false;
            }
            if (targetHarbor.ownerPlayerId == localPlayerId)
            {
                reason = L.T("Cannot attack your own Harbor.", "Kendi limanınıza saldıramazsınız.");
                return false;
            }

            PlayerState targetOwner = GetPlayer(targetHarbor.ownerPlayerId);
            if (targetOwner != null && !player.IsAlliedWith(targetOwner))
            {
                int cfDays = GetCeasefireRemainingDays(player.playerId, targetOwner.playerId);
                if (cfDays > 0)
                {
                    reason = L.T($"Ceasefire active with {GetPlayerDisplayName(targetOwner.playerId)} ({cfDays}d left)!",
                        $"{GetPlayerDisplayName(targetOwner.playerId)} ile ateşkes aktif ({cfDays} gün kaldı)!");
                    return false;
                }
                if (!player.IsAtWarWith(targetOwner))
                {
                    reason = L.T($"Declare War on {GetPlayerDisplayName(targetOwner.playerId)} first!", $"Önce {GetPlayerDisplayName(targetOwner.playerId)} ülkesine Savaş Açın!");
                    return false;
                }
            }

            Region fromReg = GetRegionById(fleet.currentRegionId);
            Region toReg = GetRegionById(targetHarbor.regionId);
            int days = (fromReg != null && toReg != null) ? CalculateTravelDays(fromReg, toReg) : 2;
            fleet.StartSail(targetHarbor.regionId, targetHarbor.settlementId, days);

            if (targetOwner != null && targetOwner.playerId == localPlayerId && player.playerId != localPlayerId)
                NotebookSoundFX.PlayBattleAlert();

            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryConvertResource(ResourceType source, ResourceType target, int sourceAmount, int targetAmount, out string reason)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.ConvertResource,
                    playerId = localPlayerId,
                    intArg1 = (int)source,
                    intArg2 = (int)target,
                    intArg3 = sourceAmount,
                    floatArg = targetAmount
                });
                reason = string.Empty;
                return true;
            }
            return ExecuteConvertResourceAuthoritative(localPlayerId, source, target, sourceAmount, targetAmount, out reason);
        }

        public bool ExecuteConvertResourceAuthoritative(int playerId, ResourceType source, ResourceType target, int sourceAmount, int targetAmount, out string reason)
        {
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Resource conversion only available in Planning phase.", "Kaynak dönüşümü yalnızca Planlama fazında yapılabilir.");
                return false;
            }

            PlayerState player = GetPlayer(playerId);
            if (player == null)
            {
                reason = L.T("Player not found.", "Oyuncu bulunamadı.");
                return false;
            }

            if (!player.HasBuildingAnywhere("trade_guild"))
            {
                reason = L.T("Build a Trade Guild first to convert resources.", "Kaynak dönüşümü için önce Ticaret Locası inşa etmelisiniz.");
                return false;
            }

            if (player.resources.Get(source) < sourceAmount)
            {
                reason = L.T($"Not enough {L.Res(source)} (need {sourceAmount}).", $"Yetersiz {L.Res(source)} ({sourceAmount} gerekli).");
                return false;
            }

            int actualOutput = player.GetInflatedOutputAmount(source, target, targetAmount);
            player.resources.Add(source, -sourceAmount);
            player.resources.Add(target, actualOutput);
            player.IncrementConversionCount(source, target);
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        // === Eş Zamanlı Canlı Anlaşma Masası & Süreli Ateşkes ===

        public int GetCeasefireRemainingDays(int playerA, int playerB)
        {
            for (int i = 0; i < ActiveCeasefires.Count; i++)
            {
                if (ActiveCeasefires[i].Matches(playerA, playerB) && ActiveCeasefires[i].remainingDays > 0)
                    return ActiveCeasefires[i].remainingDays;
            }
            return 0;
        }

        public bool TryOpenNegotiation(int targetPlayerId, out string reason)
        {
            reason = string.Empty;
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Negotiations are only available during Planning phase.", "Anlaşmalar yalnızca Planlama fazında yapılabilir.");
                return false;
            }
            if (targetPlayerId == localPlayerId)
            {
                reason = L.T("Cannot negotiate with yourself.", "Kendinizle anlaşma yapamazsınız.");
                return false;
            }

            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.OpenNegotiation,
                    playerId = localPlayerId,
                    intArg1 = targetPlayerId
                });
                return true;
            }

            return ExecuteOpenNegotiationAuthoritative(localPlayerId, targetPlayerId, out reason);
        }

        public bool ExecuteOpenNegotiationAuthoritative(int initiatorId, int targetId, out string reason)
        {
            PlayerState a = GetPlayer(initiatorId);
            PlayerState b = GetPlayer(targetId);
            if (a == null || b == null || a == b)
            {
                reason = L.T("Invalid negotiation target.", "Geçersiz anlaşma hedefi.");
                return false;
            }

            ActiveNegotiation = new LiveTreatySession
            {
                sessionId = Guid.NewGuid().ToString("N"),
                playerAId = initiatorId,
                playerBId = targetId,
                ceasefireDays = 5,
                tributeDays = 5,
                tributePayerId = initiatorId,
                tributeResource = ResourceType.Gold,
                isActive = true
            };
            OnNegotiationUpdated?.Invoke(ActiveNegotiation);
            reason = string.Empty;
            return true;
        }

        public bool TryUpdateNegotiation(LiveTreatySession updated)
        {
            if (updated == null) return false;
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.UpdateNegotiation,
                    playerId = localPlayerId,
                    strArg = JsonUtility.ToJson(updated)
                });
                return true;
            }
            return ExecuteUpdateNegotiationAuthoritative(localPlayerId, updated, out _);
        }

        public bool ExecuteUpdateNegotiationAuthoritative(int actorId, LiveTreatySession updated, out string reason)
        {
            if (ActiveNegotiation == null || !ActiveNegotiation.isActive || updated == null)
            {
                reason = L.T("No active negotiation.", "Aktif anlaşma yok.");
                return false;
            }

            ActiveNegotiation.offerFromA = updated.offerFromA;
            ActiveNegotiation.offerFromB = updated.offerFromB;
            ActiveNegotiation.includeCeasefire = updated.includeCeasefire;
            ActiveNegotiation.ceasefireDays = Mathf.Clamp(updated.ceasefireDays, 1, 15);
            ActiveNegotiation.includeAlliance = updated.includeAlliance;
            ActiveNegotiation.includePeace = updated.includePeace;
            ActiveNegotiation.includeTribute = updated.includeTribute;
            ActiveNegotiation.tributePayerId = updated.tributePayerId;
            ActiveNegotiation.tributeResource = updated.tributeResource;
            ActiveNegotiation.tributeDailyAmount = Mathf.Max(0, updated.tributeDailyAmount);
            ActiveNegotiation.tributeDays = Mathf.Clamp(updated.tributeDays, 1, 15);
            // Herhangi bir madde değiştiğinde onayları sıfırla
            ActiveNegotiation.acceptedByA = false;
            ActiveNegotiation.acceptedByB = false;

            OnNegotiationUpdated?.Invoke(ActiveNegotiation);
            reason = string.Empty;
            return true;
        }

        public bool TryConfirmNegotiation(out string reason)
        {
            reason = string.Empty;
            if (ActiveNegotiation == null || !ActiveNegotiation.isActive)
            {
                reason = L.T("No active negotiation.", "Aktif anlaşma yok.");
                return false;
            }

            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.ConfirmNegotiation,
                    playerId = localPlayerId
                });
                return true;
            }

            return ExecuteConfirmNegotiationAuthoritative(localPlayerId, out reason);
        }

        public bool ExecuteConfirmNegotiationAuthoritative(int actorId, out string reason)
        {
            reason = string.Empty;
            if (ActiveNegotiation == null || !ActiveNegotiation.isActive)
            {
                reason = L.T("No active negotiation.", "Aktif anlaşma yok.");
                return false;
            }

            bool isOnline = NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline;
            if (actorId == ActiveNegotiation.playerAId) ActiveNegotiation.acceptedByA = true;
            if (actorId == ActiveNegotiation.playerBId) ActiveNegotiation.acceptedByB = true;

            if (!isOnline)
            {
                // Çevrimdışı / yerel testte doğrudan iki taraf onaylamış gibi uygula
                ActiveNegotiation.acceptedByA = true;
                ActiveNegotiation.acceptedByB = true;
            }

            if (!(ActiveNegotiation.acceptedByA && ActiveNegotiation.acceptedByB))
            {
                OnNegotiationUpdated?.Invoke(ActiveNegotiation);
                return true;
            }

            LiveTreatySession s = ActiveNegotiation;
            PlayerState pA = GetPlayer(s.playerAId);
            PlayerState pB = GetPlayer(s.playerBId);
            if (pA == null || pB == null)
            {
                reason = L.T("Player not found.", "Oyuncu bulunamadı.");
                return false;
            }

            if (!pA.resources.CanAfford(s.offerFromA))
            {
                s.acceptedByA = false;
                s.acceptedByB = false;
                reason = L.T($"{GetPlayerDisplayName(pA.playerId)} cannot afford offered resources!",
                    $"{GetPlayerDisplayName(pA.playerId)} teklif edilen kaynaklara sahip değil!");
                OnNegotiationUpdated?.Invoke(s);
                return false;
            }
            if (!pB.resources.CanAfford(s.offerFromB))
            {
                s.acceptedByA = false;
                s.acceptedByB = false;
                reason = L.T($"{GetPlayerDisplayName(pB.playerId)} cannot afford offered resources!",
                    $"{GetPlayerDisplayName(pB.playerId)} teklif edilen kaynaklara sahip değil!");
                OnNegotiationUpdated?.Invoke(s);
                return false;
            }

            // Doğrudan kaynak transferi (Ticaret antlaşması veya Loca şartı yok)
            pA.resources.TrySpend(s.offerFromA);
            pB.resources.Add(s.offerFromA);
            pB.resources.TrySpend(s.offerFromB);
            pA.resources.Add(s.offerFromB);

            List<string> summaryPartsEn = new List<string>();
            List<string> summaryPartsTr = new List<string>();

            if (s.includeCeasefire)
            {
                int days = Mathf.Clamp(s.ceasefireDays, 1, 15);
                ActiveCeasefires.RemoveAll(c => c.Matches(pA.playerId, pB.playerId));
                ActiveCeasefires.Add(new ActiveCeasefireEntry
                {
                    playerAId = pA.playerId,
                    playerBId = pB.playerId,
                    remainingDays = days
                });
                pA.SetTreaty(pB.playerId, TreatyType.Ceasefire, true);
                pB.SetTreaty(pA.playerId, TreatyType.Ceasefire, true);
                pA.SetTreaty(pB.playerId, TreatyType.War, false);
                pB.SetTreaty(pA.playerId, TreatyType.War, false);
                summaryPartsEn.Add($"Ceasefire ({days}d)");
                summaryPartsTr.Add($"Ateşkes ({days} gün)");
            }

            if (s.includeAlliance)
            {
                pA.SetTreaty(pB.playerId, TreatyType.Alliance, true);
                pB.SetTreaty(pA.playerId, TreatyType.Alliance, true);
                pA.SetTreaty(pB.playerId, TreatyType.War, false);
                pB.SetTreaty(pA.playerId, TreatyType.War, false);
                summaryPartsEn.Add("Alliance");
                summaryPartsTr.Add("İttifak");
            }

            if (s.includePeace)
            {
                pA.SetTreaty(pB.playerId, TreatyType.War, false);
                pB.SetTreaty(pA.playerId, TreatyType.War, false);
                summaryPartsEn.Add("Peace");
                summaryPartsTr.Add("Barış");
            }

            if (s.includeTribute && s.tributeDailyAmount > 0)
            {
                int payerId = s.tributePayerId == pB.playerId ? pB.playerId : pA.playerId;
                int recvId = payerId == pA.playerId ? pB.playerId : pA.playerId;
                int tDays = Mathf.Clamp(s.tributeDays, 1, 15);
                ActiveTributeTreaties.Add(new ActiveTributeTreaty
                {
                    treatyId = Guid.NewGuid().ToString("N"),
                    payerPlayerId = payerId,
                    receiverPlayerId = recvId,
                    resourceType = s.tributeResource,
                    dailyAmount = s.tributeDailyAmount,
                    remainingDays = tDays
                });
                summaryPartsEn.Add($"Tribute {s.tributeDailyAmount} {s.tributeResource}/d ({tDays}d)");
                summaryPartsTr.Add($"Haraç {s.tributeDailyAmount} {L.Res(s.tributeResource)}/g ({tDays} gün)");
            }

            string enClauses = summaryPartsEn.Count > 0 ? string.Join(" + ", summaryPartsEn) : "Resource Exchange";
            string trClauses = summaryPartsTr.Count > 0 ? string.Join(" + ", summaryPartsTr) : "Kaynak Takası";
            LogTreatyHistory(
                $"{GetPlayerDisplayName(pA.playerId)} <-> {GetPlayerDisplayName(pB.playerId)}: {enClauses}",
                $"{GetPlayerDisplayName(pA.playerId)} <-> {GetPlayerDisplayName(pB.playerId)}: {trClauses}");

            ActiveNegotiation = null;
            OnNegotiationUpdated?.Invoke(null);
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public bool TryCloseNegotiation()
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.CloseNegotiation,
                    playerId = localPlayerId
                });
                return true;
            }
            return ExecuteCloseNegotiationAuthoritative(localPlayerId);
        }

        public bool ExecuteCloseNegotiationAuthoritative(int actorId)
        {
            ActiveNegotiation = null;
            OnNegotiationUpdated?.Invoke(null);
            return true;
        }

        public void LogTreatyHistory(string summaryEn, string summaryTr)
        {
            TreatyHistory.Add(new TreatyHistoryEntry
            {
                day = currentDay,
                summaryEn = summaryEn,
                summaryTr = summaryTr
            });
        }

        // === Gelişmiş Diplomasi: Çoklu Antlaşma Teklifleri & Ordu Geçiş İzni ===

        public bool TrySendMultiTreatyProposal(
            int targetPlayerId,
            bool iPayTribute,
            ResourceType resource,
            int dailyAmount,
            int durationDays,
            bool includeCeasefire,
            bool includeAlliance,
            bool includeMilitaryAccess,
            bool includeTrade,
            out string reason)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                int flags = (includeCeasefire ? 1 : 0) |
                            (includeAlliance ? 2 : 0) |
                            (includeMilitaryAccess ? 4 : 0) |
                            (includeTrade ? 8 : 0);
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.SendTributeProposal,
                    playerId = localPlayerId,
                    intArg1 = targetPlayerId,
                    floatArg = iPayTribute ? 1f : 0f,
                    intArg2 = (int)resource,
                    intArg3 = Mathf.Max(0, dailyAmount),
                    strArg = $"{Mathf.Max(1, durationDays)}|{flags}"
                });
                reason = string.Empty;
                return true;
            }

            return ExecuteSendTributeProposalAuthoritative(
                localPlayerId, targetPlayerId, iPayTribute, resource, dailyAmount, durationDays,
                includeCeasefire, includeAlliance, includeMilitaryAccess, includeTrade, out reason);
        }

        public bool TrySendTributeProposal(int targetPlayerId, bool iPayTribute, ResourceType resource, int dailyAmount, int durationDays, out string reason)
        {
            return TrySendMultiTreatyProposal(targetPlayerId, iPayTribute, resource, dailyAmount, durationDays, true, false, false, false, out reason);
        }

        public bool ExecuteSendTributeProposalAuthoritative(int fromPlayerId, int toPlayerId, bool fromPaysTribute, ResourceType resource, int dailyAmount, int durationDays, out string reason)
        {
            return ExecuteSendTributeProposalAuthoritative(fromPlayerId, toPlayerId, fromPaysTribute, resource, dailyAmount, durationDays, true, false, false, false, out reason);
        }

        public bool ExecuteSendTributeProposalAuthoritative(
            int fromPlayerId,
            int toPlayerId,
            bool fromPaysTribute,
            ResourceType resource,
            int dailyAmount,
            int durationDays,
            bool includeCeasefire,
            bool includeAlliance,
            bool includeMilitaryAccess,
            bool includeTrade,
            out string reason)
        {
            PlayerState fromP = GetPlayer(fromPlayerId);
            PlayerState toP = GetPlayer(toPlayerId);
            if (fromP == null || toP == null || fromPlayerId == toPlayerId || durationDays <= 0)
            {
                reason = L.T("Invalid treaty proposal.", "Geçersiz antlaşma teklifi.");
                return false;
            }
            if (dailyAmount <= 0 && !includeCeasefire && !includeAlliance && !includeMilitaryAccess && !includeTrade)
            {
                reason = L.T("Select at least one treaty clause or tribute.", "En az bir antlaşma maddesi veya haraç seçin.");
                return false;
            }

            // Aynı kişiler arasındaki eski bekleyen teklifi güncelle
            PendingProposals.RemoveAll(p =>
                p.kind == DiplomaticProposalKind.TributeCeasefire &&
                ((p.fromPlayerId == fromPlayerId && p.toPlayerId == toPlayerId) ||
                 (p.fromPlayerId == toPlayerId && p.toPlayerId == fromPlayerId)));

            PendingProposals.Add(new DiplomaticProposal
            {
                proposalId = Guid.NewGuid().ToString("N").Substring(0, 8),
                kind = DiplomaticProposalKind.TributeCeasefire,
                fromPlayerId = fromPlayerId,
                toPlayerId = toPlayerId,
                tributePayerId = fromPaysTribute ? fromPlayerId : toPlayerId,
                tributeReceiverId = fromPaysTribute ? toPlayerId : fromPlayerId,
                resourceType = resource,
                dailyAmount = Mathf.Max(0, dailyAmount),
                durationDays = durationDays,
                includeCeasefire = includeCeasefire,
                includeAlliance = includeAlliance,
                includeMilitaryAccess = includeMilitaryAccess,
                includeTrade = includeTrade
            });

            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryRespondTributeProposal(string proposalId, bool accept, out string reason)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.RespondTributeProposal,
                    playerId = localPlayerId,
                    strArg = proposalId,
                    intArg1 = accept ? 1 : 0
                });
                reason = string.Empty;
                return true;
            }
            return ExecuteRespondTributeProposalAuthoritative(localPlayerId, proposalId, accept, out reason);
        }

        public bool ExecuteRespondTributeProposalAuthoritative(int responderId, string proposalId, bool accept, out string reason)
        {
            DiplomaticProposal prop = PendingProposals.Find(p => p.proposalId == proposalId);
            if (prop == null || prop.toPlayerId != responderId)
            {
                reason = L.T("Proposal not found.", "Teklif bulunamadı.");
                return false;
            }

            PendingProposals.Remove(prop);

            if (accept)
            {
                PlayerState a = GetPlayer(prop.fromPlayerId);
                PlayerState b = GetPlayer(prop.toPlayerId);

                if (prop.dailyAmount > 0)
                {
                    ActiveTributeTreaties.Add(new ActiveTributeTreaty
                    {
                        treatyId = prop.proposalId,
                        payerPlayerId = prop.tributePayerId,
                        receiverPlayerId = prop.tributeReceiverId,
                        resourceType = prop.resourceType,
                        dailyAmount = prop.dailyAmount,
                        remainingDays = prop.durationDays
                    });
                }

                List<string> clausesEn = new List<string>();
                List<string> clausesTr = new List<string>();

                if (prop.includeCeasefire)
                {
                    a?.SetTreaty(prop.toPlayerId, TreatyType.Ceasefire, true);
                    b?.SetTreaty(prop.fromPlayerId, TreatyType.Ceasefire, true);
                    a?.SetTreaty(prop.toPlayerId, TreatyType.War, false);
                    b?.SetTreaty(prop.fromPlayerId, TreatyType.War, false);
                    clausesEn.Add("Peace/Ceasefire");
                    clausesTr.Add("Barış/Ateşkes");
                }
                if (prop.includeAlliance)
                {
                    a?.SetTreaty(prop.toPlayerId, TreatyType.Alliance, true);
                    b?.SetTreaty(prop.fromPlayerId, TreatyType.Alliance, true);
                    a?.SetTreaty(prop.toPlayerId, TreatyType.War, false);
                    b?.SetTreaty(prop.fromPlayerId, TreatyType.War, false);
                    clausesEn.Add("Alliance");
                    clausesTr.Add("İttifak");
                }
                if (prop.includeMilitaryAccess)
                {
                    a?.SetTreaty(prop.toPlayerId, TreatyType.MilitaryAccess, true);
                    b?.SetTreaty(prop.fromPlayerId, TreatyType.MilitaryAccess, true);
                    clausesEn.Add("Military Access");
                    clausesTr.Add("Geçiş İzni");
                }
                if (prop.includeTrade)
                {
                    a?.SetTreaty(prop.toPlayerId, TreatyType.Trade, true);
                    b?.SetTreaty(prop.fromPlayerId, TreatyType.Trade, true);
                    clausesEn.Add("Trade Pact");
                    clausesTr.Add("Ticaret Antlaşması");
                }
                if (prop.dailyAmount > 0)
                {
                    string payerName = GetPlayer(prop.tributePayerId)?.displayName ?? $"P{prop.tributePayerId + 1}";
                    string recName = GetPlayer(prop.tributeReceiverId)?.displayName ?? $"P{prop.tributeReceiverId + 1}";
                    clausesEn.Add($"{payerName}->{recName} {prop.dailyAmount} {prop.resourceType}/day ({prop.durationDays}d)");
                    clausesTr.Add($"{payerName}->{recName} {prop.dailyAmount} {L.Res(prop.resourceType)}/gün ({prop.durationDays}g)");
                }

                string nA = a?.displayName ?? $"P{prop.fromPlayerId + 1}";
                string nB = b?.displayName ?? $"P{prop.toPlayerId + 1}";
                LogTreatyHistory(
                    $"{nA} & {nB} signed: {string.Join(", ", clausesEn)}",
                    $"{nA} & {nB} imzaladı: {string.Join(", ", clausesTr)}");
            }

            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryRequestMilitaryAccess(int targetPlayerId, out string reason)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.RequestMilitaryAccess,
                    playerId = localPlayerId,
                    intArg1 = targetPlayerId
                });
                reason = string.Empty;
                return true;
            }
            return ExecuteRequestMilitaryAccessAuthoritative(localPlayerId, targetPlayerId, out reason);
        }

        public bool ExecuteRequestMilitaryAccessAuthoritative(int fromPlayerId, int toPlayerId, out string reason)
        {
            if (fromPlayerId == toPlayerId || GetPlayer(fromPlayerId) == null || GetPlayer(toPlayerId) == null)
            {
                reason = L.T("Invalid target.", "Geçersiz hedef.");
                return false;
            }

            PendingProposals.RemoveAll(p =>
                p.kind == DiplomaticProposalKind.MilitaryAccess &&
                p.fromPlayerId == fromPlayerId && p.toPlayerId == toPlayerId);

            PendingProposals.Add(new DiplomaticProposal
            {
                proposalId = Guid.NewGuid().ToString("N").Substring(0, 8),
                kind = DiplomaticProposalKind.MilitaryAccess,
                fromPlayerId = fromPlayerId,
                toPlayerId = toPlayerId
            });

            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryRespondMilitaryAccess(string proposalId, bool accept, out string reason)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.RespondMilitaryAccess,
                    playerId = localPlayerId,
                    strArg = proposalId,
                    intArg1 = accept ? 1 : 0
                });
                reason = string.Empty;
                return true;
            }
            return ExecuteRespondMilitaryAccessAuthoritative(localPlayerId, proposalId, accept, out reason);
        }

        public bool ExecuteRespondMilitaryAccessAuthoritative(int responderId, string proposalId, bool accept, out string reason)
        {
            DiplomaticProposal prop = PendingProposals.Find(p => p.proposalId == proposalId && p.kind == DiplomaticProposalKind.MilitaryAccess);
            if (prop == null || prop.toPlayerId != responderId)
            {
                reason = L.T("Request not found.", "Talep bulunamadı.");
                return false;
            }

            PendingProposals.Remove(prop);

            if (accept)
            {
                PlayerState requester = GetPlayer(prop.fromPlayerId);
                requester?.SetTreaty(prop.toPlayerId, TreatyType.MilitaryAccess, true);
            }
            else if (prop.fromPlayerId == localPlayerId)
            {
                OnMilitaryAccessDeniedPrompt?.Invoke(prop.fromPlayerId, prop.toPlayerId);
            }

            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryRequestEdgePassage(int targetPlayerId, DiplomaticProposalKind kind, string objectId, out string reason)
        {
            if (kind != DiplomaticProposalKind.BridgePassage && kind != DiplomaticProposalKind.GatePassage)
            {
                reason = L.T("Invalid passage request.", "Geçersiz geçiş isteği.");
                return false;
            }

            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.RequestEdgePassage,
                    playerId = localPlayerId,
                    intArg1 = targetPlayerId,
                    intArg2 = (int)kind,
                    strArg = objectId
                });
                reason = string.Empty;
                return true;
            }
            return ExecuteRequestEdgePassageAuthoritative(localPlayerId, targetPlayerId, kind, objectId, out reason);
        }

        public bool ExecuteRequestEdgePassageAuthoritative(int fromPlayerId, int toPlayerId, DiplomaticProposalKind kind, string objectId, out string reason)
        {
            if (fromPlayerId == toPlayerId || string.IsNullOrEmpty(objectId) || GetPlayer(fromPlayerId) == null || GetPlayer(toPlayerId) == null)
            {
                reason = L.T("Invalid passage target.", "Geçersiz geçiş hedefi.");
                return false;
            }

            PendingProposals.RemoveAll(p => p.kind == kind && p.fromPlayerId == fromPlayerId && p.toPlayerId == toPlayerId && p.targetObjectId == objectId);
            PendingProposals.Add(new DiplomaticProposal
            {
                proposalId = Guid.NewGuid().ToString("N").Substring(0, 8),
                kind = kind,
                fromPlayerId = fromPlayerId,
                toPlayerId = toPlayerId,
                targetObjectId = objectId
            });

            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryRespondEdgePassage(string proposalId, bool accept, out string reason)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.RespondEdgePassage,
                    playerId = localPlayerId,
                    strArg = proposalId,
                    intArg1 = accept ? 1 : 0
                });
                reason = string.Empty;
                return true;
            }
            return ExecuteRespondEdgePassageAuthoritative(localPlayerId, proposalId, accept, out reason);
        }

        public bool ExecuteRespondEdgePassageAuthoritative(int responderId, string proposalId, bool accept, out string reason)
        {
            DiplomaticProposal prop = PendingProposals.Find(p =>
                p.proposalId == proposalId &&
                (p.kind == DiplomaticProposalKind.BridgePassage || p.kind == DiplomaticProposalKind.GatePassage));
            if (prop == null || prop.toPlayerId != responderId)
            {
                reason = L.T("Passage request not found.", "Geçiş talebi bulunamadı.");
                return false;
            }

            PendingProposals.Remove(prop);

            if (accept)
            {
                PlayerState requester = GetPlayer(prop.fromPlayerId);
                if (requester != null)
                {
                    if (prop.kind == DiplomaticProposalKind.BridgePassage) requester.approvedBridgeIds.Add(prop.targetObjectId);
                    else requester.approvedGateIds.Add(prop.targetObjectId);
                }
            }

            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryDeclareWar(int targetPlayerId, out string reason)
        {
            PlayerState local = GetPlayer(localPlayerId);
            PlayerState target = GetPlayer(targetPlayerId);
            if (local == null || target == null || local == target)
            {
                reason = L.T("Invalid war target.", "Geçersiz savaş hedefi.");
                return false;
            }
            if (local.IsAlliedWith(target))
            {
                bool allowBetrayal = RoomSettings.Instance != null && RoomSettings.Instance.allowBetrayal;
                if (!allowBetrayal)
                {
                    reason = L.T("Cannot declare war on an ally when betrayal is disabled.", "İhanet kapalıyken müttefike savaş açılamaz.");
                    return false;
                }
            }
            int cfDays = GetCeasefireRemainingDays(local.playerId, target.playerId);
            if (cfDays > 0)
            {
                reason = L.T($"Cannot declare war during ceasefire ({cfDays} days left).", $"Ateşkes sürerken savaş açılamaz ({cfDays} gün kaldı).");
                return false;
            }
            reason = string.Empty;
            return TryDeclareWarForDeniedPassage(targetPlayerId);
        }

        public bool TryDeclareWarForDeniedPassage(int targetPlayerId)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.DeclareWarOnDeniedPassage,
                    playerId = localPlayerId,
                    intArg1 = targetPlayerId
                });
                return true;
            }
            return ExecuteDeclareWarForDeniedPassageAuthoritative(localPlayerId, targetPlayerId);
        }

        public bool ExecuteDeclareWarForDeniedPassageAuthoritative(int attackerId, int defenderId)
        {
            PlayerState a = GetPlayer(attackerId);
            PlayerState b = GetPlayer(defenderId);
            if (a == null || b == null || a == b) return false;
            if (a.IsAlliedWith(b) && (RoomSettings.Instance == null || !RoomSettings.Instance.allowBetrayal))
                return false;

            a.SetTreaty(defenderId, TreatyType.Ceasefire, false);
            b.SetTreaty(attackerId, TreatyType.Ceasefire, false);
            a.SetTreaty(defenderId, TreatyType.Alliance, false);
            b.SetTreaty(attackerId, TreatyType.Alliance, false);
            a.SetTreaty(defenderId, TreatyType.Trade, false);
            b.SetTreaty(attackerId, TreatyType.Trade, false);
            a.SetTreaty(defenderId, TreatyType.MilitaryAccess, false);
            b.SetTreaty(attackerId, TreatyType.MilitaryAccess, false);
            a.SetTreaty(defenderId, TreatyType.War, true);
            b.SetTreaty(attackerId, TreatyType.War, true);

            ActiveTributeTreaties.RemoveAll(t =>
                (t.payerPlayerId == attackerId && t.receiverPlayerId == defenderId) ||
                (t.payerPlayerId == defenderId && t.receiverPlayerId == attackerId));

            LogTreatyHistory(
                $"{a.displayName} declared WAR on {b.displayName}!",
                $"{a.displayName}, {b.displayName} ülkesine SAVAŞ ilan etti!");

            if (attackerId == localPlayerId || defenderId == localPlayerId)
                NotebookSoundFX.PlayBattleAlert();

            OnWorldStateChanged?.Invoke();
            return true;
        }

        public bool TryToggleAllianceTreaty(int targetPlayerId, out string reason)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.ToggleAlliance,
                    playerId = localPlayerId,
                    intArg1 = targetPlayerId
                });
                reason = string.Empty;
                return true;
            }
            return ExecuteToggleAllianceAuthoritative(localPlayerId, targetPlayerId, out reason);
        }

        public bool ExecuteToggleAllianceAuthoritative(int playerId, int targetPlayerId, out string reason)
        {
            PlayerState local = GetPlayer(playerId);
            PlayerState target = GetPlayer(targetPlayerId);
            if (local == null || target == null || local == target)
            {
                reason = L.T("Invalid diplomatic target.", "Geçersiz diplomatik hedef.");
                return false;
            }

            bool allowBetrayal = RoomSettings.Instance != null && RoomSettings.Instance.allowBetrayal;

            if (local.IsAlliedWith(target))
            {
                if (!allowBetrayal)
                {
                    reason = L.T("Betrayal is disabled in room settings.", "Bu odada ihanet ayarı kapalı.");
                    return false;
                }
                local.SetTreaty(targetPlayerId, TreatyType.Alliance, false);
                target.SetTreaty(local.playerId, TreatyType.Alliance, false);
                if (local.teamId == target.teamId) local.teamId = local.playerId + 100;
                LogTreatyHistory(
                    $"{local.displayName} broke Alliance with {target.displayName}!",
                    $"{local.displayName}, {target.displayName} ile İttifakını bozdu!");
            }
            else
            {
                if (!allowBetrayal && RoomSettings.Instance != null && RoomSettings.Instance.allianceMode != AllianceMode.FreeForAll)
                {
                    reason = L.T("Cannot form new alliances in fixed team mode.", "Sabit takımlı modda yeni ittifak kurulamaz.");
                    return false;
                }
                local.SetTreaty(targetPlayerId, TreatyType.Alliance, true);
                target.SetTreaty(local.playerId, TreatyType.Alliance, true);
                local.SetTreaty(targetPlayerId, TreatyType.War, false);
                target.SetTreaty(local.playerId, TreatyType.War, false);
                LogTreatyHistory(
                    $"{local.displayName} & {target.displayName} formed an Alliance.",
                    $"{local.displayName} & {target.displayName} İttifak kurdu.");
            }

            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryToggleCeasefire(int targetPlayerId, out string reason)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.ToggleCeasefire,
                    playerId = localPlayerId,
                    intArg1 = targetPlayerId
                });
                reason = string.Empty;
                return true;
            }
            return ExecuteToggleCeasefireAuthoritative(localPlayerId, targetPlayerId, out reason);
        }

        public bool ExecuteToggleCeasefireAuthoritative(int playerId, int targetPlayerId, out string reason)
        {
            PlayerState local = GetPlayer(playerId);
            PlayerState target = GetPlayer(targetPlayerId);
            if (local == null || target == null || local == target)
            {
                reason = L.T("Invalid target.", "Geçersiz hedef.");
                return false;
            }

            bool active = !local.HasCeasefireWith(target);
            local.SetTreaty(targetPlayerId, TreatyType.Ceasefire, active);
            target.SetTreaty(playerId, TreatyType.Ceasefire, active);
            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TrySendTradeGift(int targetPlayerId, ResourceType resType, int amount, out string reason)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.SendTrade,
                    playerId = localPlayerId,
                    intArg1 = targetPlayerId,
                    intArg2 = (int)resType,
                    intArg3 = amount
                });
                reason = string.Empty;
                return true;
            }
            return ExecuteSendTradeAuthoritative(localPlayerId, targetPlayerId, resType, amount, out reason);
        }

        public bool ExecuteSendTradeAuthoritative(int playerId, int targetPlayerId, ResourceType resType, int amount, out string reason)
        {
            PlayerState sender = GetPlayer(playerId);
            PlayerState receiver = GetPlayer(targetPlayerId);
            if (sender == null || receiver == null || amount <= 0)
            {
                reason = L.T("Invalid trade.", "Geçersiz ticaret.");
                return false;
            }

            if (!sender.HasBuildingAnywhere("trade_guild"))
            {
                reason = L.T("Build a Trade Guild to send resources.", "Ticaret için Ticaret Locası inşa etmelisiniz.");
                return false;
            }

            if (!sender.HasTradeAgreementWith(receiver))
            {
                reason = L.T("You must sign a Trade Agreement first.", "Önce Ticaret Antlaşması imzalamalısınız.");
                return false;
            }

            if (sender.resources.Get(resType) < amount)
            {
                reason = L.T($"Not enough {L.Res(resType)}.", $"Yeterli {L.Res(resType)} yok.");
                return false;
            }

            int delivered = Mathf.Max(1, Mathf.FloorToInt(amount * 0.90f));
            sender.resources.Add(resType, -amount);
            receiver.resources.Add(resType, delivered);
            LogTreatyHistory(
                $"{sender.displayName} sent {amount} {resType} to {receiver.displayName} ({delivered} delivered after 10% tax)",
                $"{sender.displayName}, {receiver.displayName} ülkesine {amount} {L.Res(resType)} gönderdi (%10 kesintiyle {delivered} ulaştı)");
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryDispatchGarrisonAttack(SettlementInstance sourceSettlement, Region targetRegion, float sendRatio, out string reason)
        {
            return TryDispatchGarrisonRoute(sourceSettlement, targetRegion, sendRatio, false, false, out reason);
        }

        public bool TryDispatchGarrisonRoute(SettlementInstance sourceSettlement, Region targetRegion, float sendRatio, bool viaSea, bool forceAttackWall, out string reason, string targetSettlementId = null)
        {
            if (sourceSettlement == null || targetRegion == null)
            {
                reason = L.T("Invalid march order.", "Geçersiz sefer emri.");
                return false;
            }

            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.DispatchMarch,
                    playerId = localPlayerId,
                    settlementId = sourceSettlement.settlementId,
                    regionId = targetRegion.regionId,
                    strArg = targetSettlementId ?? string.Empty,
                    intArg1 = viaSea ? 1 : 0,
                    intArg2 = forceAttackWall ? 1 : 0,
                    floatArg = sendRatio
                });
                reason = string.Empty;
                return true;
            }

            return ExecuteDispatchMarchAuthoritative(localPlayerId, sourceSettlement, targetRegion, sendRatio, viaSea, forceAttackWall, out reason, targetSettlementId);
        }

        public bool ExecuteDispatchMarchAuthoritative(int playerId, SettlementInstance sourceSettlement, Region targetRegion, float sendRatio, out string reason)
        {
            return ExecuteDispatchMarchAuthoritative(playerId, sourceSettlement, targetRegion, sendRatio, false, false, out reason, null);
        }

        public bool ExecuteDispatchMarchAuthoritative(int playerId, SettlementInstance sourceSettlement, Region targetRegion, float sendRatio, bool viaSea, bool forceAttackWall, out string reason, string targetSettlementId = null)
        {
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Armies can only march in Planning phase.", "Ordu seferi yalnızca Planlama fazında başlatılabilir.");
                return false;
            }

            PlayerState player = GetPlayer(playerId);
            if (sourceSettlement == null || sourceSettlement.ownerPlayerId != player.playerId || targetRegion == null)
            {
                reason = L.T("Invalid march order.", "Geçersiz sefer emri.");
                return false;
            }

            // Önce bölgedeki orduyu bul; yoksa yerleşke garnizonuna bak
            Army sourceArmy = player.GetStationedArmyInRegion(sourceSettlement.regionId);
            bool usingRegionArmy = sourceArmy != null && sourceArmy.HasAliveUnits();
            if (!usingRegionArmy)
            {
                if (sourceSettlement.garrison == null || !sourceSettlement.garrison.HasAliveUnits())
                {
                    reason = L.T("No army stationed in this region.", "Bu bölgede gönderilecek ordu yok.");
                    return false;
                }
                sourceArmy = sourceSettlement.garrison;
            }

            float ratio = Mathf.Clamp(sendRatio <= 0f ? 1f : sendRatio, 0.1f, 1f);
            bool willSplitNewArmy = !usingRegionArmy || ratio < 0.99f;

            player.armies.RemoveAll(a => a == null || !a.HasAliveUnits());
            if (willSplitNewArmy && player.armies.Count >= player.unlockedCommanderSlots)
            {
                reason = L.T($"Commander limit reached ({player.armies.Count}/{player.unlockedCommanderSlots}). Send 100% or hire a Commander!",
                    $"Yetersiz komutan ({player.armies.Count}/{player.unlockedCommanderSlots}). Ordunun %100'ünü gönderin veya yeni komutan alın!");
                return false;
            }

            Region fromRegion = GetRegionById(sourceSettlement.regionId);
            SettlementInstance targetSet = !string.IsNullOrEmpty(targetSettlementId) ? FindSettlementById(targetSettlementId) : null;
            bool sameRegionEnemySettlement = fromRegion != null && fromRegion == targetRegion && targetSet != null && targetSet.ownerPlayerId != player.playerId;

            if (fromRegion == null || (fromRegion == targetRegion && !sameRegionEnemySettlement))
            {
                reason = L.T("Target region must differ from source region.", "Hedef bölge mevcut bölgeden farklı olmalıdır.");
                return false;
            }
            int ownerIdForWar = targetSet != null ? targetSet.ownerPlayerId : targetRegion.ownerPlayerID;
            PlayerState targetOwner = ownerIdForWar != -1 ? GetPlayer(ownerIdForWar) : null;
            if (targetOwner != null && targetOwner != player && !player.IsAlliedWith(targetOwner))
            {
                int cfDays = GetCeasefireRemainingDays(player.playerId, targetOwner.playerId);
                if (cfDays > 0)
                {
                    reason = L.T($"Ceasefire active with {GetPlayerDisplayName(targetOwner.playerId)} ({cfDays}d left)!",
                        $"{GetPlayerDisplayName(targetOwner.playerId)} ile ateşkes aktif ({cfDays} gün kaldı)!");
                    return false;
                }
                if (!player.IsAtWarWith(targetOwner))
                {
                    reason = L.T($"Declare War on {GetPlayerDisplayName(targetOwner.playerId)} first before attacking!",
                        $"Saldırmadan önce {GetPlayerDisplayName(targetOwner.playerId)} ülkesine Savaş Açmalısınız!");
                    return false;
                }
            }

            List<(UnitDefinitionSO def, int takeCount)> toTransfer = new List<(UnitDefinitionSO, int)>();
            int totalToSend = 0;

            for (int i = 0; i < sourceArmy.formation.Count; i++)
            {
                UnitStack st = sourceArmy.formation[i];
                if (!st.IsAlive) continue;
                int take = ratio >= 0.99f ? st.count : Mathf.Clamp(Mathf.CeilToInt(st.count * ratio), 1, st.count);
                toTransfer.Add((st.definition, take));
                totalToSend += take;
            }

            WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
            bool needsSea = !sameRegionEnemySettlement && grid != null && grid.RequiresSeaCrossing(fromRegion.regionIndex, targetRegion.regionIndex);
            string blockingWallId = string.Empty;

            if (grid != null && !sameRegionEnemySettlement)
            {
                ExpeditionRoutePlan plan = grid.FindExpeditionRoute(sourceSettlement, targetRegion, player, GetPlayer, viaSea);
                if (!plan.isValid)
                {
                    reason = plan.statusMessage;
                    return false;
                }
                if (plan.blockedByEnemyBridge && !plan.requiresSea)
                {
                    reason = L.T("Route uses an unpermitted Bridge! Request bridge access or choose Sea route.",
                        "Rota izinsiz bir Köprüden geçiyor! Köprü izni isteyin veya Deniz rotasını seçin.");
                    return false;
                }
                if (plan.blockedByWallOrGate && !plan.requiresSea)
                {
                    if (!forceAttackWall)
                    {
                        reason = L.T("Route is blocked by a Wall/Gate! Request gate passage or confirm Wall Siege.",
                            "Rota Sur/Kapı ile kapalı! Kapı izni isteyin veya Duvar Kuşatması ile gönderin.");
                        return false;
                    }
                    blockingWallId = plan.blockingWallId;
                }
                needsSea = plan.requiresSea;
            }

            if (needsSea)
            {
                int transportCap = player.GetTotalTroopTransportCapacity(catalog);
                if (transportCap < totalToSend)
                {
                    reason = L.T(
                        $"Insufficient ships, cannot send army! (Capacity: {transportCap} / Army: {totalToSend})",
                        $"Gemi yetersiz, ordu gönderemiyoruz! (Kapasite: {transportCap} / Ordu: {totalToSend})");
                    return false;
                }
            }

            int travelDays = sameRegionEnemySettlement ? 1 : CalculateTravelDays(fromRegion, targetRegion);

            if (usingRegionArmy && ratio >= 0.99f)
            {
                sourceArmy.viaSea = needsSea;
                sourceArmy.blockingWallId = blockingWallId;
                sourceArmy.targetSettlementId = targetSettlementId ?? string.Empty;
                sourceArmy.originSettlementId = sourceSettlement.settlementId;
                sourceArmy.StartMarch(targetRegion.regionId, travelDays);
            }
            else
            {
                Army expedition = new Army(
                    $"army_{player.playerId}_{player.armies.Count + 1}",
                    player.playerId,
                    $"{player.displayName} #{player.armies.Count + 1}",
                    sourceSettlement.regionId
                );
                expedition.viaSea = needsSea;
                expedition.blockingWallId = blockingWallId;
                expedition.targetSettlementId = targetSettlementId ?? string.Empty;
                expedition.originSettlementId = sourceSettlement.settlementId;

                for (int i = 0; i < toTransfer.Count; i++)
                {
                    UnitDefinitionSO def = toTransfer[i].def;
                    int take = toTransfer[i].takeCount;
                    for (int s = 0; s < sourceArmy.formation.Count; s++)
                    {
                        UnitStack gst = sourceArmy.formation[s];
                        if (gst.definition == def && gst.count > 0)
                        {
                            int actual = Mathf.Min(take, gst.count);
                            gst.count -= actual;
                            if (gst.count <= 0) gst.frontUnitRemainingHp = 0;
                            expedition.AddUnits(def, actual);
                            break;
                        }
                    }
                }
                sourceArmy.formation.RemoveAll(s => !s.IsAlive);
                expedition.StartMarch(targetRegion.regionId, travelDays);
                player.armies.Add(expedition);
            }

            if (targetOwner != null && targetOwner.playerId == localPlayerId && player.playerId != localPlayerId)
                NotebookSoundFX.PlayBattleAlert();

            RefreshSettlementVisual(sourceSettlement);
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryRecallArmy(Army army, out string reason)
        {
            if (army == null)
            {
                reason = L.T("Invalid army.", "Geçersiz ordu.");
                return false;
            }

            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.RecallArmy,
                    playerId = localPlayerId,
                    strArg = army.armyId
                });
                reason = string.Empty;
                return true;
            }

            return ExecuteRecallArmyAuthoritative(army, out reason);
        }

        public bool ExecuteRecallArmyAuthoritative(Army army, out string reason)
        {
            if (currentPhase != GamePhase.Planning || army == null || !army.isMarching)
            {
                reason = L.T("Only marching armies can be recalled in Planning phase.", "Yalnızca Planlama fazında seferdeki ordu geri çağrılabilir.");
                return false;
            }

            PlayerState player = GetPlayer(army.ownerPlayerId);
            if (player == null || player.settlements.Count == 0)
            {
                reason = L.T("No home settlement to return to.", "Geri dönülecek yerleşke bulunamadı.");
                return false;
            }

            string homeRegionId = player.settlements[0].regionId;
            Region current = GetRegionById(army.currentRegionId);
            Region home = GetRegionById(homeRegionId);
            int returnDays = Mathf.Max(1, CalculateTravelDays(current, home) / 2);

            army.RerouteOrRetreat(homeRegionId, returnDays);
            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public void StartPlanningPhase()
        {
            float duration = 300f;
            if (RoomSettings.Instance != null)
            {
                duration = currentDay <= 1
                    ? RoomSettings.Instance.firstDayDurationInSeconds
                    : RoomSettings.Instance.dayDurationInSeconds;
            }
            dayRemainingSeconds = duration;
            last15SecWarned = false;

            for (int i = 0; i < Players.Count; i++)
            {
                Players[i].isReady = false;
            }

            SetPhase(GamePhase.Planning);
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
        }

        public void SetPlayerReady(int playerId, bool ready = true)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.SetReady,
                    playerId = playerId,
                    intArg1 = ready ? 1 : 0,
                    intArg2 = currentDay
                });
                return;
            }

            ExecuteSetPlayerReadyAuthoritative(playerId, ready);
        }

        public void ExecuteSetPlayerReadyAuthoritative(int playerId, bool ready)
        {
            if (currentPhase != GamePhase.Planning) return;

            PlayerState player = GetPlayer(playerId);
            if (player == null || !player.isAlive) return;

            player.isReady = ready;
            OnWorldStateChanged?.Invoke();

            if (NetworkGameBridge.Instance == null || !NetworkGameBridge.Instance.IsOnline)
            {
                if (AreAllAlivePlayersReady())
                {
                    ExecuteEndPlanningAuthoritative();
                }
            }
        }

        public void SetLocalPlayerReady()
        {
            SetPlayerReady(localPlayerId, true);
        }

        public bool AreAllAlivePlayersReadyPublic() => AreAllAlivePlayersReady();

        public int GetReadyMask()
        {
            int mask = 0;
            for (int i = 0; i < Players.Count && i < 30; i++)
            {
                if (Players[i].isReady) mask |= (1 << i);
            }
            return mask;
        }

        public void ApplyReadyMask(int mask, int day)
        {
            if (day > 0 && day != currentDay) return;
            for (int i = 0; i < Players.Count && i < 30; i++)
            {
                Players[i].isReady = (mask & (1 << i)) != 0;
            }
            OnWorldStateChanged?.Invoke();
        }

        private bool AreAllAlivePlayersReady()
        {
            for (int i = 0; i < Players.Count; i++)
            {
                if (Players[i].isAlive && !Players[i].isReady)
                    return false;
            }
            return true;
        }

        public static int GetDisplayTravelDays(int internalTicks) => Mathf.Max(0, internalTicks - 1);

        /// <summary>
        /// Kendi/Müttefik bitişik kara-köprü = 1 tik (0 gün bekleme, ertesi gün varış),
        /// normal = 2 tik (1 gün bekleme), en uzak deniz aşırı = 3 tik (2 gün bekleme).
        /// </summary>
        public int CalculateTravelDays(Region fromRegion, Region toRegion)
        {
            if (fromRegion == null || toRegion == null) return 2;

            WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
            if (grid != null && fromRegion.regionIndex >= 0 && toRegion.regionIndex >= 0)
            {
                bool adjacent = grid.AreRegionsAdjacent(fromRegion.regionIndex, toRegion.regionIndex);
                bool sea = grid.RequiresSeaCrossing(fromRegion.regionIndex, toRegion.regionIndex);

                PlayerState fromOwner = fromRegion.ownerPlayerID != -1 ? GetPlayer(fromRegion.ownerPlayerID) : null;
                PlayerState toOwner = toRegion.ownerPlayerID != -1 ? GetPlayer(toRegion.ownerPlayerID) : null;
                bool friendlyTarget = fromOwner != null && toOwner != null &&
                                      (fromOwner == toOwner || fromOwner.IsAlliedWith(toOwner));

                if (adjacent && !sea && friendlyTarget)
                    return 1; // 4. gün gönder -> 5. gün varış (0 gün)

                if (!sea || adjacent)
                    return 2; // 4. gün gönder -> 5. gün yolda -> 6. gün savaş (1 gün)

                float dist = fromRegion.GetDistanceTo(toRegion);
                return dist >= 7.5f ? 3 : 2; // En uzak yerler en fazla 2 gün (3 tik)
            }

            float fallbackDist = fromRegion.GetDistanceTo(toRegion);
            return fallbackDist >= 7.5f ? 3 : 2;
        }

        public void ExecuteEndPlanningAuthoritative()
        {
            if (currentPhase != GamePhase.Planning) return;
            AdvanceAllMarchingArmies();

            if (PendingBattles.Count > 0)
            {
                NotebookSoundFX.PlayBattleAlert();
                SetPhase(GamePhase.BattleResolution);
                if (battleRoutine != null) StopCoroutine(battleRoutine);
                battleRoutine = StartCoroutine(RunBattleQueueRoutine());
            }
            else
            {
                FinalizeDayAndStartNext();
            }
        }

        private void AdvanceAllMarchingArmies()
        {
            for (int p = 0; p < Players.Count; p++)
            {
                PlayerState player = Players[p];
                for (int a = 0; a < player.armies.Count; a++)
                {
                    Army army = player.armies[a];
                    if (!army.isMarching || !army.HasAliveUnits()) continue;

                    bool arrived = army.AdvanceMarchDay();
                    if (!arrived) continue;

                    Region targetRegion = GetRegionById(army.currentRegionId);
                    if (targetRegion == null) continue;

                    // Yol üzerinde yıkılmayı bekleyen duvar / kapı varsa önce duvarın dibinde kuşatma savaşı yapılır
                    if (!string.IsNullOrEmpty(army.blockingWallId))
                    {
                        WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
                        MapWallEdgeSegment wallSeg = grid != null ? grid.mapWallEdges.Find(w => w != null && w.wallId == army.blockingWallId && w.IsStanding) : null;
                        if (wallSeg != null)
                        {
                            PlayerState wallOwner = GetPlayer(wallSeg.ownerPlayerId);
                            bool permittedNow = wallSeg.IsGate && (wallSeg.ownerPlayerId == player.playerId ||
                                player.approvedGateIds.Contains(wallSeg.wallId) ||
                                (wallOwner != null && (player.IsAlliedWith(wallOwner) || player.HasMilitaryAccessTo(wallOwner))));

                            if (!permittedNow)
                            {
                                PendingBattles.Enqueue(new PendingBattleOrder
                                {
                                    attackerArmy = army,
                                    targetRegion = targetRegion,
                                    targetSettlement = targetRegion.Settlements.Count > 0 ? targetRegion.Settlements[0] : null,
                                    blockingWall = wallSeg
                                });
                                continue;
                            }
                        }
                        army.blockingWallId = string.Empty;
                    }

                    EnqueueArrivalActionForRegion(player, army, targetRegion);
                }

                // Donanma seferlerini ilerlet
                for (int f = 0; f < player.fleets.Count; f++)
                {
                    Fleet fleet = player.fleets[f];
                    if (fleet == null || !fleet.isSailing || !fleet.HasAliveShips()) continue;
                    if (!fleet.AdvanceSailDay()) continue;

                    SettlementInstance targetHarbor = FindSettlementById(fleet.targetHarborId);
                    Region targetReg = GetRegionById(fleet.currentRegionId);
                    if (targetHarbor == null || targetReg == null) continue;

                    if (targetHarbor.ownerPlayerId == player.playerId)
                    {
                        fleet.originHarborId = targetHarbor.settlementId;
                        continue;
                    }

                    PendingBattles.Enqueue(new PendingBattleOrder
                    {
                        isNavalBattle = true,
                        attackerFleet = fleet,
                        targetRegion = targetReg,
                        targetSettlement = targetHarbor
                    });
                }
            }
        }

        private void EnqueueArrivalActionForRegion(PlayerState player, Army army, Region targetRegion)
        {
            if (player == null || army == null || targetRegion == null || !army.HasAliveUnits()) return;

            SettlementInstance targetSettlement = !string.IsNullOrEmpty(army.targetSettlementId)
                ? FindSettlementById(army.targetSettlementId)
                : null;
            if (targetSettlement != null && targetSettlement.regionId != targetRegion.regionId)
                targetSettlement = null;

            if (targetSettlement == null)
            {
                // Öncelik: düşman yerleşkesi, yoksa ilk yerleşke
                for (int i = 0; i < targetRegion.Settlements.Count; i++)
                {
                    SettlementInstance s = targetRegion.Settlements[i];
                    if (s == null) continue;
                    PlayerState sOwner = GetPlayer(s.ownerPlayerId);
                    if (s.ownerPlayerId != player.playerId && (sOwner == null || !player.IsAlliedWith(sOwner)))
                    {
                        targetSettlement = s;
                        break;
                    }
                }
                if (targetSettlement == null && targetRegion.Settlements.Count > 0)
                    targetSettlement = targetRegion.Settlements[0];
            }

            // Bölgede hiç yerleşke yoksa doğrudan bölgeyi ele geçir
            if (targetSettlement == null)
            {
                if (targetRegion.ownerPlayerID != player.playerId)
                {
                    PlayerState prevOwner = targetRegion.ownerPlayerID != -1 ? GetPlayer(targetRegion.ownerPlayerID) : null;
                    if (prevOwner != null && (player.IsAlliedWith(prevOwner) || player.HasCeasefireWith(prevOwner) || player.HasMilitaryAccessTo(prevOwner)))
                    {
                        ReturnArmyToOriginOrRemove(player, army);
                        return;
                    }

                    Color newCol = DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(player.playerId) : Color.black;
                    targetRegion.SetOwner(player.playerId, newCol, false);
                    CheckPlayerEliminatedIfNoRegions(prevOwner);
                    CheckVictoryCondition();
                }

                ReturnArmyToOriginOrRemove(player, army);
                return;
            }

            PlayerState settlementOwner = GetPlayer(targetSettlement.ownerPlayerId);
            if (targetSettlement.ownerPlayerId == player.playerId || (settlementOwner != null && player.IsAlliedWith(settlementOwner)))
            {
                TransferArmyToSettlementGarrison(army, targetSettlement);
                player.armies.Remove(army);
                return;
            }

            if (settlementOwner != null && (player.HasCeasefireWith(settlementOwner) || player.HasMilitaryAccessTo(settlementOwner)))
            {
                ReturnArmyToOriginOrRemove(player, army);
                return;
            }

            PendingBattles.Enqueue(new PendingBattleOrder
            {
                attackerArmy = army,
                targetRegion = targetRegion,
                targetSettlement = targetSettlement
            });
        }

        private void ReturnArmyToOriginOrRemove(PlayerState player, Army army)
        {
            if (player == null || army == null) return;
            SettlementInstance origin = !string.IsNullOrEmpty(army.originSettlementId)
                ? FindSettlementById(army.originSettlementId)
                : null;
            if (origin != null && origin.ownerPlayerId == player.playerId)
            {
                TransferArmyToSettlementGarrison(army, origin);
            }
            else if (player.settlements.Count > 0)
            {
                TransferArmyToSettlementGarrison(army, player.settlements[0]);
            }
            player.armies.Remove(army);
        }

        private void TransferArmyToSettlementGarrison(Army army, SettlementInstance settlement)
        {
            for (int s = 0; s < army.formation.Count; s++)
            {
                if (army.formation[s].IsAlive)
                    settlement.garrison.AddUnits(army.formation[s].definition, army.formation[s].count);
            }
            army.formation.Clear();
            RefreshSettlementVisual(settlement);
        }

        public void ConfirmActiveBattle(int playerId)
        {
            if (ActiveBattle == null) return;
            if (playerId == ActiveBattle.attackerPlayerId) battleConfirmedAttacker = true;
            if (playerId == ActiveBattle.defenderPlayerId) battleConfirmedDefender = true;
        }

        private IEnumerator WaitForBattleConfirmation(BattleState battle)
        {
            battleConfirmedAttacker = false;
            battleConfirmedDefender = battle == null || battle.defenderPlayerId < 0;

            bool isOnline = NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline;
            if (!isOnline && battle != null)
            {
                // Tek oyunculu/yerel testte sadece aktif local oyuncunun onayı beklenir (diğer taraf otomatik onaylı)
                if (localPlayerId != battle.attackerPlayerId) battleConfirmedAttacker = true;
                if (localPlayerId != battle.defenderPlayerId) battleConfirmedDefender = true;
            }

            float wait = 5.0f;
            while (wait > 0f && !(battleConfirmedAttacker && battleConfirmedDefender))
            {
                OnBattleConfirmationTick?.Invoke(battle, wait);
                wait -= Time.deltaTime;
                yield return null;
            }

            battleConfirmedAttacker = true;
            battleConfirmedDefender = true;
            OnBattleConfirmationTick?.Invoke(battle, 0f);
        }

        private IEnumerator RunBattleQueueRoutine()
        {
            float stepInterval = RoomSettings.Instance != null ? RoomSettings.Instance.battleStepIntervalSeconds : 2f;

            while (PendingBattles.Count > 0)
            {
                PendingBattleOrder order = PendingBattles.Dequeue();
                if (order.isNavalBattle)
                {
                    yield return StartCoroutine(ResolveNavalBattleOrderRoutine(order, stepInterval));
                    continue;
                }

                if (order.attackerArmy == null || !order.attackerArmy.HasAliveUnits())
                {
                    continue;
                }

                if (order.blockingWall != null && order.blockingWall.IsStanding)
                {
                    WallSegmentInstance wallProxy = new WallSegmentInstance(
                        order.blockingWall.definition,
                        new Vector2Int(order.blockingWall.startX, order.blockingWall.startY),
                        new Vector2Int(order.blockingWall.startX + order.blockingWall.length, order.blockingWall.startY));
                    wallProxy.currentHealth = order.blockingWall.currentHealth;

                    ActiveBattle = new BattleState(
                        Guid.NewGuid().ToString("N"),
                        order.targetRegion != null ? order.targetRegion.regionId : "Wall",
                        order.blockingWall.wallId,
                        order.attackerArmy,
                        null,
                        new List<WallSegmentInstance> { wallProxy },
                        isWallSiegeOnly: true
                    );

                    yield return StartCoroutine(WaitForBattleConfirmation(ActiveBattle));

                    while (ActiveBattle.outcome == BattleOutcome.Ongoing)
                    {
                        yield return new WaitForSeconds(stepInterval);
                        BattleStepReport report = BattleSimulator.ExecuteNextStep(ActiveBattle);
                        order.blockingWall.currentHealth = wallProxy.currentHealth;
                        OnBattleStepExecuted?.Invoke(ActiveBattle, report);
                    }

                    OnBattleCompleted?.Invoke(ActiveBattle);
                    bool wallBroken = !order.blockingWall.IsStanding;
                    ActiveBattle = null;

                    if (wallBroken)
                    {
                        NotebookMapBuilder.Instance?.GridMap?.CleanupDestroyedWalls();
                        NotebookMapBuilder.Instance?.RemoveMapWallVisual(order.blockingWall.wallId);
                        order.attackerArmy.blockingWallId = string.Empty;
                        PlayerState atkPlayer = GetPlayer(order.attackerArmy.ownerPlayerId);
                        EnqueueArrivalActionForRegion(atkPlayer, order.attackerArmy, order.targetRegion);
                    }
                    continue;
                }

                if (order.targetSettlement == null) continue;

                // Savunan = Rakibin o bölgedeki bölge ordusu + saldırılan yerleşkenin garnizonu
                PlayerState defOwner = GetPlayer(order.targetSettlement.ownerPlayerId);
                Army defRegionArmy = defOwner != null ? defOwner.GetStationedArmyInRegion(order.targetRegion.regionId) : null;
                Army combinedDefender = new Army(
                    $"combined_def_{order.targetSettlement.settlementId}",
                    order.targetSettlement.ownerPlayerId,
                    defOwner != null ? defOwner.displayName : "Defense",
                    order.targetRegion.regionId);

                int initialRegionCount = defRegionArmy != null ? defRegionArmy.GetTotalSoldierCount() : 0;
                int initialGarrisonCount = order.targetSettlement.garrison != null ? order.targetSettlement.garrison.GetTotalSoldierCount() : 0;

                if (defRegionArmy != null)
                {
                    for (int i = 0; i < defRegionArmy.formation.Count; i++)
                    {
                        UnitStack st = defRegionArmy.formation[i];
                        if (st.IsAlive) combinedDefender.AddUnits(st.definition, st.count);
                    }
                }
                if (order.targetSettlement.garrison != null)
                {
                    for (int i = 0; i < order.targetSettlement.garrison.formation.Count; i++)
                    {
                        UnitStack st = order.targetSettlement.garrison.formation[i];
                        if (st.IsAlive) combinedDefender.AddUnits(st.definition, st.count);
                    }
                }

                ActiveBattle = new BattleState(
                    Guid.NewGuid().ToString("N"),
                    order.targetRegion.regionId,
                    order.targetSettlement.settlementId,
                    order.attackerArmy,
                    combinedDefender,
                    order.targetSettlement.walls
                );

                yield return StartCoroutine(WaitForBattleConfirmation(ActiveBattle));

                while (ActiveBattle.outcome == BattleOutcome.Ongoing)
                {
                    yield return new WaitForSeconds(stepInterval);

                    BattleStepReport report = BattleSimulator.ExecuteNextStep(ActiveBattle);
                    OnBattleStepExecuted?.Invoke(ActiveBattle, report);
                }

                // Savaş sonrası hayatta kalan savunmacıları bölge ordusu ve garnizona geri dağıt
                if (ActiveBattle.outcome == BattleOutcome.AttackerWon)
                {
                    if (defRegionArmy != null)
                    {
                        defRegionArmy.formation.Clear();
                        defOwner?.armies.Remove(defRegionArmy);
                    }
                    order.targetSettlement.garrison?.formation.Clear();
                }
                else
                {
                    int totalSurviving = combinedDefender.GetTotalSoldierCount();
                    int totalInitial = Mathf.Max(1, initialRegionCount + initialGarrisonCount);
                    if (defRegionArmy != null)
                    {
                        float regRatio = (float)initialRegionCount / totalInitial;
                        int regKeep = Mathf.RoundToInt(totalSurviving * regRatio);
                        DistributeSurvivorsToArmy(combinedDefender, defRegionArmy, regKeep);
                        if (!defRegionArmy.HasAliveUnits()) defOwner?.armies.Remove(defRegionArmy);
                    }
                    if (order.targetSettlement.garrison != null)
                    {
                        DistributeSurvivorsToArmy(combinedDefender, order.targetSettlement.garrison, int.MaxValue);
                    }
                }

                ResolveBattleOutcome(ActiveBattle, order);
                OnBattleCompleted?.Invoke(ActiveBattle);
                ActiveBattle = null;
            }

            FinalizeDayAndStartNext();
        }

        private IEnumerator ResolveNavalBattleOrderRoutine(PendingBattleOrder order, float stepInterval)
        {
            if (order == null || order.attackerFleet == null || !order.attackerFleet.HasAliveShips() || order.targetSettlement == null)
                yield break;

            Fleet atkFleet = order.attackerFleet;
            PlayerState atkPlayer = GetPlayer(atkFleet.ownerPlayerId);
            PlayerState defPlayer = GetPlayer(order.targetSettlement.ownerPlayerId);
            Fleet defFleet = defPlayer != null ? defPlayer.GetStationedFleetAtHarbor(order.targetSettlement.settlementId) : null;

            int initAtkShips = atkFleet.GetTotalShipCount();
            int initDefShips = defFleet != null ? defFleet.GetTotalShipCount() : 0;
            int harborDefHp = 120;
            int harborDefDmg = 12;

            yield return new WaitForSeconds(Mathf.Min(1.5f, stepInterval));

            int safety = 0;
            while (atkFleet.HasAliveShips() && ((defFleet != null && defFleet.HasAliveShips()) || harborDefHp > 0) && safety < 50)
            {
                safety++;
                int atkDmg = atkFleet.GetTotalDamage();
                int defDmg = (defFleet != null && defFleet.HasAliveShips() ? defFleet.GetTotalDamage() : 0) + (harborDefHp > 0 ? harborDefDmg : 0);

                // Saldıran donanma hasar uygular
                int remAtk = atkDmg;
                if (defFleet != null && defFleet.HasAliveShips())
                {
                    for (int i = 0; i < defFleet.ships.Count && remAtk > 0; i++)
                    {
                        if (defFleet.ships[i].IsAlive) remAtk -= defFleet.ships[i].ApplyDamage(remAtk);
                    }
                }
                if (remAtk > 0 && harborDefHp > 0)
                {
                    harborDefHp = Mathf.Max(0, harborDefHp - remAtk);
                }

                // Savunan donanma & liman hasar uygular
                int remDef = defDmg;
                for (int i = 0; i < atkFleet.ships.Count && remDef > 0; i++)
                {
                    if (atkFleet.ships[i].IsAlive) remDef -= atkFleet.ships[i].ApplyDamage(remDef);
                }

                yield return new WaitForSeconds(0.25f);
            }

            bool atkWon = atkFleet.HasAliveShips() && (defFleet == null || !defFleet.HasAliveShips()) && harborDefHp <= 0;
            int endAtkShips = atkFleet.GetTotalShipCount();
            int endDefShips = defFleet != null ? defFleet.GetTotalShipCount() : 0;

            if (atkWon)
            {
                if (defFleet != null)
                {
                    defFleet.ships.Clear();
                    defPlayer?.fleets.Remove(defFleet);
                }

                if (defPlayer != null) defPlayer.settlements.Remove(order.targetSettlement);
                if (atkPlayer != null && !atkPlayer.settlements.Contains(order.targetSettlement))
                    atkPlayer.settlements.Add(order.targetSettlement);

                order.targetSettlement.TransferOwnership(atkFleet.ownerPlayerId);
                atkFleet.originHarborId = order.targetSettlement.settlementId;
                atkFleet.currentRegionId = order.targetRegion.regionId;
                atkFleet.targetHarborId = string.Empty;
                atkFleet.targetRegionId = string.Empty;

                if (atkPlayer != null) atkPlayer.battlesWon++;
                RefreshSettlementVisual(order.targetSettlement);
                RefreshAllMapShipVisuals();
            }
            else
            {
                atkFleet.ships.Clear();
                atkPlayer?.fleets.Remove(atkFleet);
                if (defPlayer != null) defPlayer.battlesWon++;
            }

            BattleHistoryEntry entry = new BattleHistoryEntry
            {
                dayNumber = currentDay,
                regionId = order.targetRegion.regionId,
                regionName = order.targetRegion.regionName,
                settlementName = L.T("Harbor (Naval Battle)", "Liman (Deniz Savaşı)"),
                attackerPlayerId = atkFleet.ownerPlayerId,
                defenderPlayerId = defPlayer != null ? defPlayer.playerId : -1,
                initialAttackerTroops = initAtkShips,
                initialDefenderTroops = initDefShips,
                attackerLost = Mathf.Max(0, initAtkShips - endAtkShips),
                defenderLost = Mathf.Max(0, initDefShips - endDefShips),
                winnerPlayerId = atkWon ? atkFleet.ownerPlayerId : (defPlayer != null ? defPlayer.playerId : -1)
            };
            BattleHistory.Insert(0, entry);
            OnPostBattleReportReady?.Invoke(entry);
            CheckVictoryCondition();
        }

        private static void DistributeSurvivorsToArmy(Army sourcePool, Army dest, int maxTake)
        {
            if (dest == null) return;
            dest.formation.Clear();
            if (sourcePool == null || maxTake <= 0) return;

            int taken = 0;
            for (int i = 0; i < sourcePool.formation.Count && taken < maxTake; i++)
            {
                UnitStack st = sourcePool.formation[i];
                if (!st.IsAlive) continue;
                int take = Mathf.Min(st.count, maxTake - taken);
                if (take > 0)
                {
                    dest.AddUnits(st.definition, take);
                    st.count -= take;
                    if (st.count <= 0) st.frontUnitRemainingHp = 0;
                    taken += take;
                }
            }
        }

        private void ResolveBattleOutcome(BattleState battle, PendingBattleOrder order)
        {
            int attackerEnd = battle.attackerArmy != null ? battle.attackerArmy.GetTotalSoldierCount() : 0;
            int defenderEnd = battle.defenderArmy != null ? battle.defenderArmy.GetTotalSoldierCount() : 0;

            BattleHistoryEntry entry = new BattleHistoryEntry
            {
                dayNumber = currentDay,
                regionId = order.targetRegion.regionId,
                regionName = order.targetRegion.regionName,
                settlementName = order.targetSettlement.definition != null
                    ? L.Name(order.targetSettlement.definition.settlementType.ToString(), order.targetSettlement.definition.displayName)
                    : "Settlement",
                attackerPlayerId = battle.attackerPlayerId,
                defenderPlayerId = battle.defenderPlayerId,
                initialAttackerTroops = battle.initialAttackerSoldiers,
                initialDefenderTroops = battle.initialDefenderSoldiers,
                attackerLost = Mathf.Max(0, battle.initialAttackerSoldiers - attackerEnd),
                defenderLost = Mathf.Max(0, battle.initialDefenderSoldiers - defenderEnd),
                winnerPlayerId = battle.outcome == BattleOutcome.AttackerWon ? battle.attackerPlayerId : battle.defenderPlayerId
            };

            if (battle.outcome == BattleOutcome.AttackerWon)
            {
                PlayerState oldOwner = GetPlayer(order.targetSettlement.ownerPlayerId);
                PlayerState newOwner = GetPlayer(battle.attackerPlayerId);
                bool wasCapital = order.targetSettlement.definition != null &&
                                  order.targetSettlement.definition.settlementType == SettlementType.Capital;

                if (newOwner != null) newOwner.battlesWon++;

                // Ganimet paylaşımı (%25 depo ganimeti + ele geçirilen binalar)
                if (oldOwner != null && newOwner != null)
                {
                    ResourceBundle loot = new ResourceBundle(
                        Mathf.Max(0, oldOwner.resources.wood / 4),
                        Mathf.Max(0, oldOwner.resources.food / 4),
                        Mathf.Max(0, oldOwner.resources.stone / 4),
                        Mathf.Max(0, oldOwner.resources.iron / 4),
                        Mathf.Max(0, oldOwner.resources.gold / 4)
                    );
                    oldOwner.resources.TrySpend(loot);
                    newOwner.resources.Add(loot);
                    entry.lootedResources = loot;
                }

                for (int i = 0; i < order.targetSettlement.buildings.Count; i++)
                {
                    BuildingDefinitionSO b = order.targetSettlement.buildings[i];
                    if (b != null) entry.capturedBuildingNames.Add(L.Name(b.buildingId, b.displayName));
                }

                if (oldOwner != null) oldOwner.settlements.Remove(order.targetSettlement);
                if (newOwner != null && !newOwner.settlements.Contains(order.targetSettlement))
                {
                    newOwner.settlements.Add(order.targetSettlement);
                }

                order.targetSettlement.TransferOwnership(battle.attackerPlayerId);

                // Kazanan orduyu ele geçirilen bölgede tut (Ordu > Ordu sekmesinde ve haritada kalsın)
                if (order.attackerArmy != null)
                {
                    order.attackerArmy.currentRegionId = order.targetRegion.regionId;
                    order.attackerArmy.originSettlementId = order.targetSettlement.settlementId;
                    order.attackerArmy.targetRegionId = string.Empty;
                    order.attackerArmy.targetSettlementId = string.Empty;
                    order.attackerArmy.isMarching = false;
                    order.attackerArmy.remainingTravelDays = 0;
                    if (newOwner != null && !newOwner.armies.Contains(order.attackerArmy) && order.attackerArmy.HasAliveUnits())
                    {
                        newOwner.armies.Add(order.attackerArmy);
                    }
                }

                // Bölgede başka düşman yerleşkesi kalmadıysa tüm bölgeyi de ele geçir (tek tek tüm şehir/yerleşkeler alınmalı)
                bool hasRemainingEnemySettlement = false;
                for (int i = 0; i < order.targetRegion.Settlements.Count; i++)
                {
                    SettlementInstance s = order.targetRegion.Settlements[i];
                    if (s == null || s == order.targetSettlement) continue;
                    PlayerState sOwner = GetPlayer(s.ownerPlayerId);
                    bool isEnemy = s.ownerPlayerId != battle.attackerPlayerId && (newOwner == null || sOwner == null || !newOwner.IsAlliedWith(sOwner));
                    if (isEnemy)
                    {
                        hasRemainingEnemySettlement = true;
                        break;
                    }
                }

                Color newCol = DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(battle.attackerPlayerId) : Color.black;
                if (!hasRemainingEnemySettlement)
                {
                    order.targetRegion.SetOwner(
                        battle.attackerPlayerId,
                        newCol,
                        wasCapital
                    );
                }
                RefreshSettlementVisual(order.targetSettlement);

                // Başkent kaybedildiyse: oda ayarında "Başkent Yıkılınca Bitsin" seçiliyse direkt ele, değilse başka Kale/Şehre devret
                if (wasCapital && oldOwner != null)
                {
                    bool elimOnCap = RoomSettings.Instance != null && RoomSettings.Instance.eliminateOnCapitalLoss;
                    SettlementInstance successor = elimOnCap ? null : FindCapitalSuccessor(oldOwner);
                    if (successor != null)
                    {
                        SettlementDefinitionSO capDef = catalog != null ? catalog.GetSettlement(SettlementType.Capital) : null;
                        if (capDef != null) successor.definition = capDef;
                        Region succReg = GetRegionById(successor.regionId);
                        if (succReg != null) succReg.isCapital = true;
                        RefreshSettlementVisual(successor);
                    }
                    else
                    {
                        EliminatePlayer(oldOwner, newOwner);
                    }
                }
                else
                {
                    CheckPlayerEliminatedIfNoRegions(oldOwner);
                }
            }
            else
            {
                PlayerState atkOwner = GetPlayer(battle.attackerPlayerId);
                PlayerState defOwner = GetPlayer(battle.defenderPlayerId);
                if (defOwner != null) defOwner.battlesWon++;
                if (order.attackerArmy != null)
                {
                    order.attackerArmy.formation.Clear();
                    atkOwner?.armies.Remove(order.attackerArmy);
                }
            }

            BattleHistory.Insert(0, entry);
            OnPostBattleReportReady?.Invoke(entry);
            CheckVictoryCondition();
        }

        private SettlementInstance FindCapitalSuccessor(PlayerState player)
        {
            if (player == null) return null;
            SettlementInstance fortressFallback = null;
            for (int i = 0; i < player.settlements.Count; i++)
            {
                SettlementInstance s = player.settlements[i];
                if (s == null || s.definition == null) continue;
                if (s.definition.settlementType == SettlementType.City) return s;
                if (s.definition.settlementType == SettlementType.Fortress && fortressFallback == null)
                    fortressFallback = s;
            }
            return fortressFallback;
        }

        private void EliminatePlayer(PlayerState loser, PlayerState conqueror)
        {
            if (loser == null || !loser.isAlive) return;
            loser.isAlive = false;

            if (conqueror != null)
            {
                Color conqCol = DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(conqueror.playerId) : Color.black;

                for (int i = loser.settlements.Count - 1; i >= 0; i--)
                {
                    SettlementInstance s = loser.settlements[i];
                    if (s == null) continue;
                    s.TransferOwnership(conqueror.playerId);
                    if (!conqueror.settlements.Contains(s)) conqueror.settlements.Add(s);
                    RefreshSettlementVisual(s);
                }
                loser.settlements.Clear();

                for (int i = 0; i < allRegions.Count; i++)
                {
                    if (allRegions[i] != null && allRegions[i].ownerPlayerID == loser.playerId)
                    {
                        allRegions[i].SetOwner(conqueror.playerId, conqCol, false);
                    }
                }
            }

            loser.armies.Clear();
            OnPlayerDefeated?.Invoke(loser);
            OnWorldStateChanged?.Invoke();
        }

        private void CheckPlayerEliminatedIfNoRegions(PlayerState player)
        {
            if (player == null || !player.isAlive) return;
            if (GetRegionsOwnedBy(player.playerId).Count == 0 && player.settlements.Count == 0)
            {
                player.isAlive = false;
                player.armies.Clear();
                OnPlayerDefeated?.Invoke(player);
            }
        }

        private void CheckVictoryCondition()
        {
            if (currentPhase == GamePhase.GameOver || allRegions.Count == 0) return;

            int winnerId = -1;
            int totalRegions = allRegions.Count;

            for (int i = 0; i < Players.Count; i++)
            {
                if (GetRegionsOwnedBy(Players[i].playerId).Count >= totalRegions)
                {
                    winnerId = Players[i].playerId;
                    break;
                }
            }

            if (winnerId < 0)
            {
                int aliveWithRegions = 0;
                int lastAliveId = -1;
                for (int i = 0; i < Players.Count; i++)
                {
                    if (Players[i].isAlive && GetRegionsOwnedBy(Players[i].playerId).Count > 0)
                    {
                        aliveWithRegions++;
                        lastAliveId = Players[i].playerId;
                    }
                }
                if (aliveWithRegions == 1)
                {
                    winnerId = lastAliveId;
                }
            }

            if (winnerId >= 0)
            {
                WinnerPlayerId = winnerId;
                for (int i = 0; i < Players.Count; i++)
                {
                    Players[i].RecordDailySnapshot(currentDay);
                }
                SetPhase(GamePhase.GameOver);
                OnGameOver?.Invoke(winnerId);
            }
        }

        private void RefreshSettlementVisual(SettlementInstance settlement)
        {
            if (settlement == null || NotebookMapBuilder.Instance == null) return;
            Color pColor = DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(settlement.ownerPlayerId) : Color.black;
            NotebookMapBuilder.Instance.CreateOrUpdateSettlementVisual(settlement, pColor);
        }

        private void FinalizeDayAndStartNext()
        {
            // Süreli Ateşkes antlaşmalarını güncelle
            for (int i = ActiveCeasefires.Count - 1; i >= 0; i--)
            {
                ActiveCeaseentryTick(i);
            }

            // Aktif Haraçlı Ateşkes antlaşmalarını uygula
            for (int i = ActiveTributeTreaties.Count - 1; i >= 0; i--)
            {
                ActiveTributeTreaty t = ActiveTributeTreaties[i];
                PlayerState payer = GetPlayer(t.payerPlayerId);
                PlayerState receiver = GetPlayer(t.receiverPlayerId);

                if (payer != null && receiver != null)
                {
                    int available = Mathf.Max(0, payer.resources.Get(t.resourceType));
                    int transfer = Mathf.Min(available, t.dailyAmount);
                    if (transfer > 0)
                    {
                        payer.resources.Add(t.resourceType, -transfer);
                        receiver.resources.Add(t.resourceType, transfer);
                    }
                }

                t.remainingDays--;
                if (t.remainingDays <= 0)
                {
                    ActiveTributeTreaties.RemoveAt(i);
                    bool stillHasTreaty = ActiveTributeTreaties.Exists(other =>
                        (other.payerPlayerId == t.payerPlayerId && other.receiverPlayerId == t.receiverPlayerId) ||
                        (other.payerPlayerId == t.receiverPlayerId && other.receiverPlayerId == t.payerPlayerId));
                    if (!stillHasTreaty)
                    {
                        payer?.SetTreaty(t.receiverPlayerId, TreatyType.Ceasefire, false);
                        receiver?.SetTreaty(t.payerPlayerId, TreatyType.Ceasefire, false);
                    }
                }
            }

            int workerFood = RoomSettings.Instance != null ? RoomSettings.Instance.workerFoodPerDay : 5;
            int soldierFood = RoomSettings.Instance != null ? RoomSettings.Instance.soldierFoodPerDay : 3;

            for (int i = 0; i < Players.Count; i++)
            {
                if (!Players[i].isAlive) continue;
                Players[i].ProcessEndOfDay(workerFood, soldierFood, out _, out _);

                // Garnizon Günlük Milis Üretimi (Sadece Şehir, Başkent ve Kale)
                UnitDefinitionSO militiaDef = GetOrCreateMilitiaDefinition();
                for (int s = 0; s < Players[i].settlements.Count; s++)
                {
                    SettlementInstance st = Players[i].settlements[s];
                    if (st == null || !st.CanProduceMilitia() || st.dailyMilitiaProduction <= 0) continue;
                    int producedCount = 0;
                    for (int m = 0; m < st.dailyMilitiaProduction; m++)
                    {
                        if (Players[i].resources.TrySpend(SettlementInstance.MilitiaCost))
                        {
                            producedCount++;
                        }
                        else break;
                    }
                    if (producedCount > 0 && st.garrison != null)
                    {
                        st.garrison.AddUnits(militiaDef, producedCount);
                    }
                }

                Players[i].RecordDailySnapshot(currentDay);
            }

            if (currentPhase == GamePhase.GameOver) return;

            currentDay++;
            OnDayChanged?.Invoke(currentDay);
            StartPlanningPhase();
        }

        private void ActiveCeaseentryTick(int i)
        {
            ActiveCeasefireEntry cf = ActiveCeasefires[i];
            cf.remainingDays--;
            if (cf.remainingDays <= 0)
            {
                ActiveCeasefires.RemoveAt(i);
                PlayerState pA = GetPlayer(cf.playerAId);
                PlayerState pB = GetPlayer(cf.playerBId);
                pA?.SetTreaty(cf.playerBId, TreatyType.Ceasefire, false);
                pB?.SetTreaty(cf.playerAId, TreatyType.Ceasefire, false);
            }
        }

        private void SetPhase(GamePhase phase)
        {
            currentPhase = phase;
            OnPhaseChanged?.Invoke(currentPhase);
        }

        public void NotifyWorldStateChanged()
        {
            OnWorldStateChanged?.Invoke();
        }

        private void SyncLocalResourceUI()
        {
            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.SyncFromPlayerState(GetLocalPlayer(), currentDay);
            }
        }
    }
}
