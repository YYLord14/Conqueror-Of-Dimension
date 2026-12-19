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
        public List<DiplomaticProposal> PendingProposals { get; } = new List<DiplomaticProposal>();
        public List<ActiveTributeTreaty> ActiveTributeTreaties { get; } = new List<ActiveTributeTreaty>();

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

        private Coroutine battleRoutine;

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
        }

        private void Update()
        {
            if (currentPhase != GamePhase.GameOver)
            {
                matchElapsedSeconds += Time.deltaTime;
            }

            if (currentPhase != GamePhase.Planning) return;

            dayRemainingSeconds -= Time.deltaTime;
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
            PendingProposals.Clear();
            ActiveTributeTreaties.Clear();

            int playerCount = 4;
            ResourceBundle startResources = new ResourceBundle(300, 300, 150, 0, 50);

            if (RoomSettings.Instance != null)
            {
                playerCount = Mathf.Clamp(RoomSettings.Instance.maxPlayers, 2, 8);
                startResources = RoomSettings.Instance.startingResources;
            }

            // Her yerleşke kendi yerel nüfusunu taşır; Başkent kurulduğunda 2 hazır ev (10 nüfus) ile başlar, köyler 0 nüfusla başlar.
            for (int i = 0; i < playerCount; i++)
            {
                int teamId = RoomSettings.Instance != null ? RoomSettings.Instance.GetTeamIdForPlayer(i) : i;
                Players.Add(new PlayerState(i, teamId, $"Player {i + 1}", startResources, 0));
            }

            if (useNotebookWorldMap)
            {
                NotebookMapBuilder.EnsureNotebookMap(this);
            }
            else if (allRegions.Count == 0)
            {
                allRegions.AddRange(FindObjectsOfType<Region>(true));
            }

            SetPhase(GamePhase.Draft);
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

        public bool TryBuildShip(ShipDefinitionSO shipDef, out string reason)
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
                    intArg1 = (int)shipDef.shipType
                });
                reason = string.Empty;
                return true;
            }

            return ExecuteBuildShipAuthoritative(localPlayerId, shipDef, out reason);
        }

        public bool ExecuteBuildShipAuthoritative(int playerId, ShipDefinitionSO shipDef, out string reason)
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
            if (!player.TryBuildShip(shipDef, catalog, out reason)) return false;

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
            if (player == null || player.resources.Get(source) < sourceAmount)
            {
                reason = L.T($"Not enough {source}.", $"Yeterli {source} yok.");
                return false;
            }

            player.resources.Add(source, -sourceAmount);
            player.resources.Add(target, targetAmount);
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        // === Gelişmiş Diplomasi: Haraçlı Ateşkes Teklifleri & Ordu Geçiş İzni ===

        public bool TrySendTributeProposal(int targetPlayerId, bool iPayTribute, ResourceType resource, int dailyAmount, int durationDays, out string reason)
        {
            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
            {
                NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
                {
                    type = (int)NetActionType.SendTributeProposal,
                    playerId = localPlayerId,
                    intArg1 = targetPlayerId,
                    floatArg = iPayTribute ? 1f : 0f,
                    intArg2 = (int)resource,
                    intArg3 = dailyAmount,
                    strArg = durationDays.ToString()
                });
                reason = string.Empty;
                return true;
            }

            return ExecuteSendTributeProposalAuthoritative(localPlayerId, targetPlayerId, iPayTribute, resource, dailyAmount, durationDays, out reason);
        }

        public bool ExecuteSendTributeProposalAuthoritative(int fromPlayerId, int toPlayerId, bool fromPaysTribute, ResourceType resource, int dailyAmount, int durationDays, out string reason)
        {
            PlayerState fromP = GetPlayer(fromPlayerId);
            PlayerState toP = GetPlayer(toPlayerId);
            if (fromP == null || toP == null || fromPlayerId == toPlayerId || dailyAmount <= 0 || durationDays <= 0)
            {
                reason = L.T("Invalid peace/tribute proposal.", "Geçersiz haraç/barış teklifi.");
                return false;
            }

            // Aynı kişiler arasındaki eski bekleyen haraç teklifini güncelle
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
                dailyAmount = dailyAmount,
                durationDays = durationDays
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
                ActiveTributeTreaties.Add(new ActiveTributeTreaty
                {
                    treatyId = prop.proposalId,
                    payerPlayerId = prop.tributePayerId,
                    receiverPlayerId = prop.tributeReceiverId,
                    resourceType = prop.resourceType,
                    dailyAmount = prop.dailyAmount,
                    remainingDays = prop.durationDays
                });

                PlayerState a = GetPlayer(prop.fromPlayerId);
                PlayerState b = GetPlayer(prop.toPlayerId);
                a?.SetTreaty(prop.toPlayerId, TreatyType.Ceasefire, true);
                b?.SetTreaty(prop.fromPlayerId, TreatyType.Ceasefire, true);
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
            if (a == null || b == null) return false;

            a.SetTreaty(defenderId, TreatyType.Ceasefire, false);
            b.SetTreaty(attackerId, TreatyType.Ceasefire, false);
            a.SetTreaty(defenderId, TreatyType.Alliance, false);
            b.SetTreaty(attackerId, TreatyType.Alliance, false);

            ActiveTributeTreaties.RemoveAll(t =>
                (t.payerPlayerId == attackerId && t.receiverPlayerId == defenderId) ||
                (t.payerPlayerId == defenderId && t.receiverPlayerId == attackerId));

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
            if (!local.HasBuildingAnywhere("council_hall"))
            {
                reason = L.T("Build a Council Hall first to sign treaties.", "Antlaşmalar için önce Meclis Binası inşa etmelisiniz.");
                return false;
            }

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

            if (!local.HasBuildingAnywhere("council_hall"))
            {
                reason = L.T("Build a Council Hall first.", "Önce Meclis Binası kurun.");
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

            if (sender.resources.Get(resType) < amount)
            {
                reason = L.T($"Not enough {resType}.", $"Yeterli {resType} yok.");
                return false;
            }

            sender.resources.Add(resType, -amount);
            receiver.resources.Add(resType, amount);
            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            reason = string.Empty;
            return true;
        }

        public bool TryDispatchGarrisonAttack(SettlementInstance sourceSettlement, Region targetRegion, float sendRatio, out string reason)
        {
            return TryDispatchGarrisonRoute(sourceSettlement, targetRegion, sendRatio, false, false, out reason);
        }

        public bool TryDispatchGarrisonRoute(SettlementInstance sourceSettlement, Region targetRegion, float sendRatio, bool viaSea, bool forceAttackWall, out string reason)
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
                    intArg1 = viaSea ? 1 : 0,
                    intArg2 = forceAttackWall ? 1 : 0,
                    floatArg = sendRatio
                });
                reason = string.Empty;
                return true;
            }

            return ExecuteDispatchMarchAuthoritative(localPlayerId, sourceSettlement, targetRegion, sendRatio, viaSea, forceAttackWall, out reason);
        }

        public bool ExecuteDispatchMarchAuthoritative(int playerId, SettlementInstance sourceSettlement, Region targetRegion, float sendRatio, out string reason)
        {
            return ExecuteDispatchMarchAuthoritative(playerId, sourceSettlement, targetRegion, sendRatio, false, false, out reason);
        }

        public bool ExecuteDispatchMarchAuthoritative(int playerId, SettlementInstance sourceSettlement, Region targetRegion, float sendRatio, bool viaSea, bool forceAttackWall, out string reason)
        {
            if (currentPhase != GamePhase.Planning)
            {
                reason = L.T("Armies can only march in Planning phase.", "Ordu seferi yalnızca Planlama fazında başlatılabilir.");
                return false;
            }

            PlayerState player = GetPlayer(playerId);
            if (player == null || sourceSettlement == null || sourceSettlement.ownerPlayerId != player.playerId || targetRegion == null)
            {
                reason = L.T("Invalid march order.", "Geçersiz sefer emri.");
                return false;
            }

            if (sourceSettlement.garrison == null || !sourceSettlement.garrison.HasAliveUnits())
            {
                reason = L.T("No soldiers in this settlement garrison.", "Bu yerleşkenin garnizonunda gönderilecek asker yok.");
                return false;
            }

            int activeArmies = 0;
            for (int i = 0; i < player.armies.Count; i++)
            {
                if (player.armies[i].isMarching && player.armies[i].HasAliveUnits()) activeArmies++;
            }
            if (activeArmies >= player.unlockedCommanderSlots)
            {
                reason = L.T($"Commander limit reached ({activeArmies}/{player.unlockedCommanderSlots}). Hire a Commander at Commander Guild!",
                    $"Komutan limiti doldu ({activeArmies}/{player.unlockedCommanderSlots}). Komutan Locasından yeni komutan alın!");
                return false;
            }

            Region fromRegion = GetRegionById(sourceSettlement.regionId);
            if (fromRegion == null || fromRegion == targetRegion)
            {
                reason = L.T("Target region must differ from source region.", "Hedef bölge mevcut bölgeden farklı olmalıdır.");
                return false;
            }

            float ratio = Mathf.Clamp(sendRatio <= 0f ? 1f : sendRatio, 0.1f, 1f);
            List<(UnitDefinitionSO def, int takeCount)> toTransfer = new List<(UnitDefinitionSO, int)>();
            int totalToSend = 0;

            for (int i = 0; i < sourceSettlement.garrison.formation.Count; i++)
            {
                UnitStack st = sourceSettlement.garrison.formation[i];
                if (!st.IsAlive) continue;
                int take = ratio >= 0.99f ? st.count : Mathf.Clamp(Mathf.CeilToInt(st.count * ratio), 1, st.count);
                toTransfer.Add((st.definition, take));
                totalToSend += take;
            }

            WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
            bool needsSea = grid != null && grid.RequiresSeaCrossing(fromRegion.regionIndex, targetRegion.regionIndex);
            string blockingWallId = string.Empty;

            if (grid != null)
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
                        $"Sea crossing needs Transport Ships! Capacity: {transportCap} / Army: {totalToSend}.",
                        $"Deniz geçişi için Taşıma Gemisi gerekli! Kapasite: {transportCap} / Ordu: {totalToSend}.");
                    return false;
                }
            }

            Army expedition = new Army(
                $"army_{player.playerId}_{player.armies.Count + 1}",
                player.playerId,
                $"Army #{player.armies.Count + 1}",
                sourceSettlement.regionId
            );
            expedition.viaSea = needsSea;
            expedition.blockingWallId = blockingWallId;

            for (int i = 0; i < toTransfer.Count; i++)
            {
                UnitDefinitionSO def = toTransfer[i].def;
                int take = toTransfer[i].takeCount;
                for (int s = 0; s < sourceSettlement.garrison.formation.Count; s++)
                {
                    UnitStack gst = sourceSettlement.garrison.formation[s];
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
            sourceSettlement.garrison.formation.RemoveAll(s => !s.IsAlive);

            int travelDays = CalculateTravelDays(fromRegion, targetRegion);
            expedition.StartMarch(targetRegion.regionId, travelDays);
            player.armies.Add(expedition);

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
            float duration = RoomSettings.Instance != null ? RoomSettings.Instance.dayDurationInSeconds : 300f;
            dayRemainingSeconds = duration;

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
                    intArg1 = ready ? 1 : 0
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

            if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsClientOnly) return;

            if (AreAllAlivePlayersReady())
            {
                NetworkGameBridge.Instance?.HostBroadcastEndPlanning();
                ExecuteEndPlanningAuthoritative();
            }
        }

        public void SetLocalPlayerReady()
        {
            SetPlayerReady(localPlayerId, true);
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

        /// <summary>
        /// Bitişik = 2 gün, aynı kıta uzak = 3 gün, deniz aşırı = 4..6 gün (en uzak köşe 6 gün).
        /// </summary>
        public int CalculateTravelDays(Region fromRegion, Region toRegion)
        {
            if (fromRegion == null || toRegion == null) return 2;

            WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
            if (grid != null && fromRegion.regionIndex >= 0 && toRegion.regionIndex >= 0)
            {
                if (grid.AreRegionsAdjacent(fromRegion.regionIndex, toRegion.regionIndex))
                {
                    return 2;
                }

                if (!grid.RequiresSeaCrossing(fromRegion.regionIndex, toRegion.regionIndex))
                {
                    return 3;
                }

                float dist = fromRegion.GetDistanceTo(toRegion);
                return Mathf.Clamp(Mathf.RoundToInt(4f + Mathf.InverseLerp(2.5f, 11.5f, dist) * 2f), 4, 6);
            }

            float fallbackDist = fromRegion.GetDistanceTo(toRegion);
            return Mathf.Clamp(Mathf.RoundToInt(2f + fallbackDist * 0.35f), 2, 6);
        }

        public void ExecuteEndPlanningAuthoritative()
        {
            if (currentPhase != GamePhase.Planning) return;
            AdvanceAllMarchingArmies();

            if (PendingBattles.Count > 0)
            {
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
            }
        }

        private void EnqueueArrivalActionForRegion(PlayerState player, Army army, Region targetRegion)
        {
            if (player == null || army == null || targetRegion == null || !army.HasAliveUnits()) return;

            if (targetRegion.ownerPlayerID == player.playerId && targetRegion.Settlements.Count > 0)
            {
                TransferArmyToSettlementGarrison(army, targetRegion.Settlements[0]);
                return;
            }

            if (targetRegion.ownerPlayerID != -1 && targetRegion.ownerPlayerID != player.playerId)
            {
                PlayerState defender = GetPlayer(targetRegion.ownerPlayerID);
                if (defender == null || targetRegion.Settlements.Count == 0) return;

                if (player.IsAlliedWith(defender))
                {
                    TransferArmyToSettlementGarrison(army, targetRegion.Settlements[0]);
                    return;
                }

                if (player.HasCeasefireWith(defender) || player.HasMilitaryAccessTo(defender))
                {
                    return;
                }

                PendingBattles.Enqueue(new PendingBattleOrder
                {
                    attackerArmy = army,
                    targetRegion = targetRegion,
                    targetSettlement = targetRegion.Settlements[0]
                });
            }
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

        private IEnumerator RunBattleQueueRoutine()
        {
            float stepInterval = RoomSettings.Instance != null ? RoomSettings.Instance.battleStepIntervalSeconds : 2f;

            while (PendingBattles.Count > 0)
            {
                PendingBattleOrder order = PendingBattles.Dequeue();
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

                ActiveBattle = new BattleState(
                    Guid.NewGuid().ToString("N"),
                    order.targetRegion.regionId,
                    order.targetSettlement.settlementId,
                    order.attackerArmy,
                    order.targetSettlement.garrison,
                    order.targetSettlement.walls
                );

                while (ActiveBattle.outcome == BattleOutcome.Ongoing)
                {
                    yield return new WaitForSeconds(stepInterval);

                    BattleStepReport report = BattleSimulator.ExecuteNextStep(ActiveBattle);
                    OnBattleStepExecuted?.Invoke(ActiveBattle, report);
                }

                ResolveBattleOutcome(ActiveBattle, order);
                OnBattleCompleted?.Invoke(ActiveBattle);
                ActiveBattle = null;
            }

            FinalizeDayAndStartNext();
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
                Color newCol = DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(battle.attackerPlayerId) : Color.black;
                order.targetRegion.SetOwner(
                    battle.attackerPlayerId,
                    newCol,
                    order.targetSettlement.definition != null && order.targetSettlement.definition.settlementType == SettlementType.Capital
                );
                RefreshSettlementVisual(order.targetSettlement);
            }

            BattleHistory.Insert(0, entry);
            OnPostBattleReportReady?.Invoke(entry);
        }

        private void RefreshSettlementVisual(SettlementInstance settlement)
        {
            if (settlement == null || NotebookMapBuilder.Instance == null) return;
            Color pColor = DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(settlement.ownerPlayerId) : Color.black;
            NotebookMapBuilder.Instance.CreateOrUpdateSettlementVisual(settlement, pColor);
        }

        private void FinalizeDayAndStartNext()
        {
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
            }

            currentDay++;
            OnDayChanged?.Invoke(currentDay);
            StartPlanningPhase();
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
