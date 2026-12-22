using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using ConquerorOfDimension.Data;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Simulation;

namespace ConquerorOfDimension.Networking
{
    public enum NetActionType
    {
        AssignPlayerId = 0,
        DraftSelect = 1,
        PlaceInitial = 2,
        BuildSettlement = 3,
        BuildBuilding = 4,
        RecruitUnits = 5,
        BuildWall = 6,
        BuildShip = 7,
        RecruitCommander = 8,
        DispatchMarch = 9,
        RecallArmy = 10,
        ConvertResource = 11,
        ToggleAlliance = 12,
        ToggleCeasefire = 13,
        SendTrade = 14,
        SetReady = 15,
        MoveGarrisonStack = 16,
        HostEndPlanning = 17,
        ChatMessage = 18,
        SendTributeProposal = 19,
        RespondTributeProposal = 20,
        RequestMilitaryAccess = 21,
        RespondMilitaryAccess = 22,
        DeclareWarOnDeniedPassage = 23,
        BuildBridge = 24,
        BuildMapWall = 25,
        RequestEdgePassage = 26,
        RespondEdgePassage = 27,
        OpenNegotiation = 28,
        UpdateNegotiation = 29,
        CloseNegotiation = 30,
        ConfirmNegotiation = 31
    }

    [Serializable]
    public class NetActionPacket
    {
        public int type;
        public int playerId;
        public string regionId;
        public string settlementId;
        public string strArg;
        public int intArg1;
        public int intArg2;
        public int intArg3;
        public float floatArg;
    }

    public class NetworkGameBridge : MonoBehaviour
    {
        public static NetworkGameBridge Instance { get; private set; }

        private const string ChannelName = "COD_NetAction";
        private bool handlerRegistered = false;
        private readonly Dictionary<ulong, int> clientToPlayerId = new Dictionary<ulong, int>();

        public bool IsOnline => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        public bool IsHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;
        public bool IsClientOnly => IsOnline && !IsHost;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            TryRegisterNetworking();
        }

        private void OnDestroy()
        {
            if (handlerRegistered && NetworkManager.Singleton != null && NetworkManager.Singleton.CustomMessagingManager != null)
            {
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler(ChannelName);
            }
            if (Instance == this) Instance = null;
        }

        public void TryRegisterNetworking()
        {
            if (!IsOnline || handlerRegistered) return;
            if (NetworkManager.Singleton.CustomMessagingManager == null) return;

            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(ChannelName, OnMessageReceived);
            handlerRegistered = true;

            if (IsHost)
            {
                AssignAllConnectedClients();
            }
            else
            {
                // İstemci sahneyi geç yüklediyse Host'tan kendi Oyuncu ID'sini talep eder
                SendPacketToServer(new NetActionPacket { type = (int)NetActionType.AssignPlayerId });
            }
        }

        private void AssignAllConnectedClients()
        {
            if (!IsHost || GamePhaseManager.Instance == null) return;

            clientToPlayerId.Clear();
            IReadOnlyList<ulong> ids = NetworkManager.Singleton.ConnectedClientsIds;
            int nextPid = 1;
            for (int i = 0; i < ids.Count; i++)
            {
                ulong cid = ids[i];
                if (cid == NetworkManager.ServerClientId)
                {
                    clientToPlayerId[cid] = 0;
                    GamePhaseManager.Instance.SetLocalPlayerId(0);
                }
                else
                {
                    int pid = nextPid++;
                    clientToPlayerId[cid] = pid;
                    SendPacketToClient(cid, new NetActionPacket
                    {
                        type = (int)NetActionType.AssignPlayerId,
                        playerId = pid
                    });
                }
            }
        }

        public void SubmitAction(NetActionPacket packet)
        {
            if (!IsOnline)
            {
                ExecuteAuthoritativeAction(packet);
                return;
            }

            if (IsHost)
            {
                HandleHostAuthoritativeAction(packet);
            }
            else
            {
                SendPacketToServer(packet);
            }
        }

        private void HandleHostAuthoritativeAction(NetActionPacket packet)
        {
            if (!ExecuteAuthoritativeAction(packet)) return;

            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (packet.type == (int)NetActionType.SetReady && gpm != null)
            {
                packet.intArg2 = gpm.CurrentDay;
                packet.intArg3 = gpm.GetReadyMask();
            }

            BroadcastToClients(packet);

            if (packet.type == (int)NetActionType.SetReady && gpm != null && gpm.AreAllAlivePlayersReadyPublic())
            {
                int day = gpm.CurrentDay;
                HostBroadcastEndPlanning(day);
                gpm.ExecuteEndPlanningAuthoritative();
            }
        }

        public void HostBroadcastEndPlanning(int day = 0)
        {
            if (!IsHost) return;
            BroadcastToClients(new NetActionPacket { type = (int)NetActionType.HostEndPlanning, intArg1 = day });
        }

        private void SendPacketToServer(NetActionPacket packet)
        {
            using (FastBufferWriter writer = new FastBufferWriter(2048, Allocator.Temp))
            {
                writer.WriteValueSafe(JsonUtility.ToJson(packet));
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(
                    ChannelName, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        private void SendPacketToClient(ulong clientId, NetActionPacket packet)
        {
            using (FastBufferWriter writer = new FastBufferWriter(2048, Allocator.Temp))
            {
                writer.WriteValueSafe(JsonUtility.ToJson(packet));
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(
                    ChannelName, clientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        private void BroadcastToClients(NetActionPacket packet)
        {
            IReadOnlyList<ulong> ids = NetworkManager.Singleton.ConnectedClientsIds;
            string json = JsonUtility.ToJson(packet);
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == NetworkManager.ServerClientId) continue;
                using (FastBufferWriter writer = new FastBufferWriter(2048, Allocator.Temp))
                {
                    writer.WriteValueSafe(json);
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(
                        ChannelName, ids[i], writer, NetworkDelivery.ReliableSequenced);
                }
            }
        }

        private void OnMessageReceived(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out string json);
            NetActionPacket packet = JsonUtility.FromJson<NetActionPacket>(json);
            if (packet == null) return;

            if (IsHost)
            {
                if (packet.type == (int)NetActionType.AssignPlayerId)
                {
                    if (!clientToPlayerId.TryGetValue(senderClientId, out int pid))
                    {
                        pid = clientToPlayerId.Count;
                        clientToPlayerId[senderClientId] = pid;
                    }
                    SendPacketToClient(senderClientId, new NetActionPacket
                    {
                        type = (int)NetActionType.AssignPlayerId,
                        playerId = pid
                    });
                    return;
                }

                HandleHostAuthoritativeAction(packet);
            }
            else
            {
                ExecuteClientPacket(packet);
            }
        }

        private void ExecuteClientPacket(NetActionPacket packet)
        {
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null) return;

            if (packet.type == (int)NetActionType.AssignPlayerId)
            {
                gpm.SetLocalPlayerId(packet.playerId);
                return;
            }

            if (packet.type == (int)NetActionType.HostEndPlanning)
            {
                if (packet.intArg1 > 0 && packet.intArg1 != gpm.CurrentDay) return;
                gpm.ExecuteEndPlanningAuthoritative();
                return;
            }

            if (packet.type == (int)NetActionType.SetReady)
            {
                if (packet.intArg2 > 0 && packet.intArg2 != gpm.CurrentDay) return;
                gpm.ExecuteSetPlayerReadyAuthoritative(packet.playerId, packet.intArg1 == 1);
                if (packet.intArg3 != 0) gpm.ApplyReadyMask(packet.intArg3, packet.intArg2);
                return;
            }

            ExecuteAuthoritativeAction(packet);
        }

        private bool ExecuteAuthoritativeAction(NetActionPacket p)
        {
            GamePhaseManager gpm = GamePhaseManager.Instance;
            if (gpm == null) return false;

            switch ((NetActionType)p.type)
            {
                case NetActionType.DraftSelect:
                    Region dr = gpm.GetRegionById(p.regionId);
                    return DraftManager.Instance != null && DraftManager.Instance.ExecuteSelectRegionAuthoritative(dr, out _);

                case NetActionType.PlaceInitial:
                    return gpm.ExecutePlaceInitialAuthoritative(p.intArg1, p.intArg2, out _, out _, out _);

                case NetActionType.BuildSettlement:
                    return gpm.ExecuteBuildSettlementAuthoritative(p.playerId, (SettlementType)p.intArg3, p.intArg1, p.intArg2, p.floatArg > 0.5f, out _, out _, out _);

                case NetActionType.BuildBuilding:
                    SettlementInstance bs = gpm.FindSettlementById(p.settlementId);
                    BuildingDefinitionSO bDef = gpm.catalog?.GetBuilding(p.strArg);
                    return gpm.ExecuteConstructBuildingAuthoritative(p.playerId, bs, bDef, out _);

                case NetActionType.RecruitUnits:
                    SettlementInstance us = gpm.FindSettlementById(p.settlementId);
                    UnitDefinitionSO uDef = gpm.catalog?.GetUnit(p.strArg);
                    return gpm.ExecuteRecruitUnitsAuthoritative(p.playerId, us, uDef, p.intArg1, out _);

                case NetActionType.BuildWall:
                    SettlementInstance ws = gpm.FindSettlementById(p.settlementId);
                    WallDefinitionSO wDef = gpm.catalog?.GetWall((WallType)p.intArg1);
                    return gpm.ExecuteBuildWallAuthoritative(p.playerId, ws, wDef, out _);

                case NetActionType.BuildShip:
                    ShipDefinitionSO sDef = gpm.catalog?.GetShip((ShipType)p.intArg1);
                    return gpm.ExecuteBuildShipAuthoritative(p.playerId, sDef, out _, gpm.FindSettlementById(p.settlementId));

                case NetActionType.RecruitCommander:
                    return gpm.ExecuteRecruitCommanderAuthoritative(p.playerId, out _);

                case NetActionType.DispatchMarch:
                    SettlementInstance src = gpm.FindSettlementById(p.settlementId);
                    Region target = gpm.GetRegionById(p.regionId);
                    return gpm.ExecuteDispatchMarchAuthoritative(p.playerId, src, target, p.floatArg, p.intArg1 == 1, p.intArg2 == 1, out _, p.strArg);

                case NetActionType.RecallArmy:
                    Army army = gpm.FindArmyById(p.playerId, p.strArg);
                    return gpm.ExecuteRecallArmyAuthoritative(army, out _);

                case NetActionType.ConvertResource:
                    return gpm.ExecuteConvertResourceAuthoritative(p.playerId, (ResourceType)p.intArg1, (ResourceType)p.intArg2, p.intArg3, Mathf.RoundToInt(p.floatArg), out _);

                case NetActionType.ToggleAlliance:
                    return gpm.ExecuteToggleAllianceAuthoritative(p.playerId, p.intArg1, out _);

                case NetActionType.ToggleCeasefire:
                    return gpm.ExecuteToggleCeasefireAuthoritative(p.playerId, p.intArg1, out _);

                case NetActionType.SendTrade:
                    return gpm.ExecuteSendTradeAuthoritative(p.playerId, p.intArg1, (ResourceType)p.intArg2, p.intArg3, out _);

                case NetActionType.SetReady:
                    if (p.intArg2 > 0 && p.intArg2 != gpm.CurrentDay) return false;
                    gpm.ExecuteSetPlayerReadyAuthoritative(p.playerId, p.intArg1 == 1);
                    return true;

                case NetActionType.MoveGarrisonStack:
                    SettlementInstance ms = gpm.FindSettlementById(p.settlementId);
                    if (ms?.garrison != null)
                    {
                        ms.garrison.MoveStack(p.intArg1, p.intArg2);
                        gpm.NotifyWorldStateChanged();
                        return true;
                    }
                    return false;

                case NetActionType.ChatMessage:
                    ConquerorOfDimension.UI.InGameChatManager.Instance?.ReceiveNetworkChat(p.playerId, p.intArg1 == 1, p.strArg);
                    return true;

                case NetActionType.SendTributeProposal:
                    {
                        string[] parts = string.IsNullOrEmpty(p.strArg) ? new[] { "5", "1" } : p.strArg.Split('|');
                        int days = parts.Length > 0 && int.TryParse(parts[0], out int dVal) ? dVal : 5;
                        int flags = parts.Length > 1 && int.TryParse(parts[1], out int fVal) ? fVal : 1;
                        return gpm.ExecuteSendTributeProposalAuthoritative(
                            p.playerId, p.intArg1, p.floatArg > 0.5f, (ResourceType)p.intArg2, p.intArg3, days,
                            (flags & 1) != 0, (flags & 2) != 0, (flags & 4) != 0, (flags & 8) != 0, out _);
                    }

                case NetActionType.RespondTributeProposal:
                    return gpm.ExecuteRespondTributeProposalAuthoritative(p.playerId, p.strArg, p.intArg1 == 1, out _);

                case NetActionType.RequestMilitaryAccess:
                    return gpm.ExecuteRequestMilitaryAccessAuthoritative(p.playerId, p.intArg1, out _);

                case NetActionType.RespondMilitaryAccess:
                    return gpm.ExecuteRespondMilitaryAccessAuthoritative(p.playerId, p.strArg, p.intArg1 == 1, out _);

                case NetActionType.DeclareWarOnDeniedPassage:
                    return gpm.ExecuteDeclareWarForDeniedPassageAuthoritative(p.playerId, p.intArg1);

                case NetActionType.BuildBridge:
                    return gpm.ExecuteBuildBridgeAuthoritative(p.playerId, p.intArg1, p.intArg2, p.intArg3 == 1, out _);

                case NetActionType.BuildMapWall:
                    WallDefinitionSO mwDef = gpm.catalog?.GetWall((WallType)p.intArg3);
                    return gpm.ExecuteBuildMapWallAuthoritative(p.playerId, mwDef, p.intArg1, p.intArg2, (EdgeOrientation)Mathf.RoundToInt(p.floatArg), out _);

                case NetActionType.RequestEdgePassage:
                    return gpm.ExecuteRequestEdgePassageAuthoritative(p.playerId, p.intArg1, (DiplomaticProposalKind)p.intArg2, p.strArg, out _);

                case NetActionType.RespondEdgePassage:
                    return gpm.ExecuteRespondEdgePassageAuthoritative(p.playerId, p.strArg, p.intArg1 == 1, out _);

                case NetActionType.OpenNegotiation:
                    return gpm.ExecuteOpenNegotiationAuthoritative(p.playerId, p.intArg1, out _);

                case NetActionType.UpdateNegotiation:
                    {
                        LiveTreatySession s = JsonUtility.FromJson<LiveTreatySession>(p.strArg);
                        return gpm.ExecuteUpdateNegotiationAuthoritative(p.playerId, s, out _);
                    }

                case NetActionType.CloseNegotiation:
                    return gpm.ExecuteCloseNegotiationAuthoritative(p.playerId);

                case NetActionType.ConfirmNegotiation:
                    return gpm.ExecuteConfirmNegotiationAuthoritative(p.playerId, out _);

                default:
                    return false;
            }
        }
    }
}
