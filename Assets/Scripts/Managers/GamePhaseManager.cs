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
        [SerializeField] private int localPlayerId = 0;

        [Header("Başlangıç Yerleşim Durumu")]
        [SerializeField] private int initialPlacementPlayerIndex = 0;
        [SerializeField] private int initialPlacementStep = 0; // 0 = Capital, 1 = Village

        [Header("Otomatik Kareli Defter Haritası ve UI")]
        [SerializeField] private bool useNotebookWorldMap = true;
        [SerializeField] private bool autoCreateNotebookUI = true;

        [Header("Sahne Referansları")]
        public List<Region> allRegions = new List<Region>();

        public List<PlayerState> Players { get; } = new List<PlayerState>();
        public Queue<PendingBattleOrder> PendingBattles { get; } = new Queue<PendingBattleOrder>();
        public BattleState ActiveBattle { get; private set; }

        public GamePhase CurrentPhase => currentPhase;
        public int CurrentDay => currentDay;
        public float DayRemainingSeconds => dayRemainingSeconds;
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
        }

        private void Update()
        {
            if (currentPhase != GamePhase.Planning) return;

            dayRemainingSeconds -= Time.deltaTime;
            if (dayRemainingSeconds <= 0f)
            {
                dayRemainingSeconds = 0f;
                // Online modda günü yalnızca Host sonlandırıp herkese bildirir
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

            int playerCount = 4;
            ResourceBundle startResources = new ResourceBundle(300, 300, 150, 0, 50);
            int basePop = 10;

            if (RoomSettings.Instance != null)
            {
                playerCount = Mathf.Clamp(RoomSettings.Instance.maxPlayers, 2, 8);
                startResources = RoomSettings.Instance.startingResources;
                basePop = RoomSettings.Instance.startingBasePopulation;
            }

            for (int i = 0; i < playerCount; i++)
            {
                int teamId = RoomSettings.Instance != null ? RoomSettings.Instance.GetTeamIdForPlayer(i) : i;
                Players.Add(new PlayerState(i, teamId, $"Player {i + 1}", startResources, basePop));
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

        // === İstemci / Yerel UI Giriş Noktaları ===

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
                    intArg3 = (int)type
                });
                reason = string.Empty;
                created = FindSettlementById($"set_{localPlayerId}_{type}_{gx}_{gy}");
                return true;
            }

            return ExecuteBuildSettlementAuthoritative(localPlayerId, type, gx, gy, out created, out placedRegion, out reason);
        }

        public bool ExecuteBuildSettlementAuthoritative(int playerId, SettlementType type, int gx, int gy, out SettlementInstance created, out Region placedRegion, out string reason)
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
            created = NotebookMapBuilder.Instance.GridMap.PlaceSettlement(def, gx, gy, playerId, id, out placedRegion, out reason);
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
            if (player == null || !player.TryRecruitUnits(settlement, unit, count, out reason))
            {
                reason = player == null ? L.T("Player not found.", "Oyuncu bulunamadı.") : L.T("Recruitment failed.", "Üretim başarısız.");
                return false;
            }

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
            if (player == null || !player.TryBuildShip(shipDef, catalog, out reason))
            {
                reason = player == null ? "Player missing" : L.T("Cannot build ship.", "Gemi inşa edilemedi.");
                return false;
            }

            SyncLocalResourceUI();
            OnWorldStateChanged?.Invoke();
            return true;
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
            if (player == null || !player.TryRecruitCommander(50, out reason))
            {
                reason = player == null ? "Player missing" : L.T("Cannot hire commander.", "Komutan alınamadı.");
                return false;
            }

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
                    floatArg = sendRatio
                });
                reason = string.Empty;
                return true;
            }

            return ExecuteDispatchMarchAuthoritative(localPlayerId, sourceSettlement, targetRegion, sendRatio, out reason);
        }

        public bool ExecuteDispatchMarchAuthoritative(int playerId, SettlementInstance sourceSettlement, Region targetRegion, float sendRatio, out string reason)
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

            // Deniz aşırı sefer için Taşıma Gemisi kapasitesi kontrolü!
            WorldGridMap grid = NotebookMapBuilder.Instance?.GridMap;
            if (grid != null && grid.RequiresSeaCrossing(fromRegion.regionIndex, targetRegion.regionIndex))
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

            // Birlikleri garnizondan yeni orduya aktar
            Army expedition = new Army(
                $"army_{player.playerId}_{player.armies.Count + 1}",
                player.playerId,
                $"Army #{player.armies.Count + 1}",
                sourceSettlement.regionId
            );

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

        public int CalculateTravelDays(Region fromRegion, Region toRegion)
        {
            if (fromRegion == null || toRegion == null) return 3;
            float dist = fromRegion.GetDistanceTo(toRegion);
            return Mathf.Clamp(Mathf.RoundToInt(3f + dist * 0.45f), 3, 8);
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

                    // Kendi bölgesine döndüyse garnizona katılır
                    if (targetRegion.ownerPlayerID == player.playerId && targetRegion.Settlements.Count > 0)
                    {
                        TransferArmyToSettlementGarrison(army, targetRegion.Settlements[0]);
                        continue;
                    }

                    // Başka oyuncunun bölgesine vardıysa: müttefik takviyesi veya savaş!
                    if (targetRegion.ownerPlayerID != -1 && targetRegion.ownerPlayerID != player.playerId)
                    {
                        PlayerState defender = GetPlayer(targetRegion.ownerPlayerID);
                        if (defender == null || targetRegion.Settlements.Count == 0) continue;

                        if (player.IsAlliedWith(defender))
                        {
                            // Müttefik bölgesini savunmaya destek!
                            TransferArmyToSettlementGarrison(army, targetRegion.Settlements[0]);
                            continue;
                        }

                        if (player.HasCeasefireWith(defender))
                        {
                            continue;
                        }

                        PendingBattles.Enqueue(new PendingBattleOrder
                        {
                            attackerArmy = army,
                            targetRegion = targetRegion,
                            targetSettlement = targetRegion.Settlements[0]
                        });
                    }
                }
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
                if (order.attackerArmy == null || order.targetSettlement == null || !order.attackerArmy.HasAliveUnits())
                {
                    continue;
                }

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
            if (battle.outcome == BattleOutcome.AttackerWon)
            {
                PlayerState oldOwner = GetPlayer(order.targetSettlement.ownerPlayerId);
                PlayerState newOwner = GetPlayer(battle.attackerPlayerId);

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
        }

        private void RefreshSettlementVisual(SettlementInstance settlement)
        {
            if (settlement == null || NotebookMapBuilder.Instance == null) return;
            Color pColor = DraftManager.Instance != null ? DraftManager.Instance.GetPlayerColor(settlement.ownerPlayerId) : Color.black;
            NotebookMapBuilder.Instance.CreateOrUpdateSettlementVisual(settlement, pColor);
        }

        private void FinalizeDayAndStartNext()
        {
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
