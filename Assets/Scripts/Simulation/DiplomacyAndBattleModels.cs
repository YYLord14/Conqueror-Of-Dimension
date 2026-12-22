using System;
using System.Collections.Generic;
using UnityEngine;
using ConquerorOfDimension.Data;

namespace ConquerorOfDimension.Simulation
{
    public enum DiplomaticProposalKind
    {
        TributeCeasefire = 0,
        MilitaryAccess = 1,
        BridgePassage = 2,
        GatePassage = 3
    }

    [Serializable]
    public class DiplomaticProposal
    {
        public string proposalId;
        public DiplomaticProposalKind kind;
        public int fromPlayerId;
        public int toPlayerId;
        public int tributePayerId;
        public int tributeReceiverId;
        public ResourceType resourceType;
        public int dailyAmount;
        public int durationDays;
        public string targetObjectId;

        // Çoklu madde desteği (Ateşkes + İttifak + Geçiş + Ticaret)
        public bool includeCeasefire;
        public bool includeAlliance;
        public bool includeMilitaryAccess;
        public bool includeTrade;
    }

    [Serializable]
    public class TreatyHistoryEntry
    {
        public int day;
        public string summaryEn;
        public string summaryTr;
    }

    [Serializable]
    public class ActiveTributeTreaty
    {
        public string treatyId;
        public int payerPlayerId;
        public int receiverPlayerId;
        public ResourceType resourceType;
        public int dailyAmount;
        public int remainingDays;
    }

    [Serializable]
    public class ActiveCeasefireEntry
    {
        public int playerAId;
        public int playerBId;
        public int remainingDays;

        public bool Matches(int a, int b)
        {
            return (playerAId == a && playerBId == b) || (playerAId == b && playerBId == a);
        }
    }

    [Serializable]
    public class LiveTreatySession
    {
        public string sessionId;
        public int playerAId;
        public int playerBId;
        public ResourceBundle offerFromA;
        public ResourceBundle offerFromB;
        public bool includeCeasefire;
        public int ceasefireDays = 5;
        public bool includeAlliance;
        public bool includePeace;
        public bool includeTribute;
        public int tributePayerId;
        public ResourceType tributeResource;
        public int tributeDailyAmount;
        public int tributeDays = 5;
        public bool acceptedByA;
        public bool acceptedByB;
        public bool isActive;
    }

    [Serializable]
    public class BattleHistoryEntry
    {
        public int dayNumber;
        public string regionId;
        public string regionName;
        public string settlementName;
        public int attackerPlayerId;
        public int defenderPlayerId;
        public int initialAttackerTroops;
        public int initialDefenderTroops;
        public int attackerLost;
        public int defenderLost;
        public int winnerPlayerId;
        public ResourceBundle lootedResources;
        public List<string> capturedBuildingNames = new List<string>();
    }

    [Serializable]
    public class IncomingAttackWarning
    {
        public string armyId;
        public int attackerPlayerId;
        public int defenderPlayerId;
        public string targetRegionId;
        public string targetRegionName;
        public int estimatedTroops;
        public int remainingDays;
    }

    public enum EdgeOrientation
    {
        Horizontal = 0,
        Vertical = 1
    }

    [Serializable]
    public class MapBridgeInstance
    {
        public string bridgeId;
        public int ownerPlayerId;
        public int originX;
        public int originY;
        public int width;
        public int height;
        public string regionIdA;
        public string regionIdB;

        public bool ContainsCell(int gx, int gy)
        {
            return gx >= originX && gx < originX + width && gy >= originY && gy < originY + height;
        }
    }

    [Serializable]
    public class MapWallEdgeSegment
    {
        public string wallId;
        public int ownerPlayerId;
        public WallDefinitionSO definition;
        public int startX;
        public int startY;
        public EdgeOrientation orientation;
        public int length;
        public int currentHealth;

        public bool IsStanding => definition != null && currentHealth > 0;
        public bool IsGate => definition != null && definition.isGate;

        public bool CoversUnitEdge(int ux, int uy, EdgeOrientation dir)
        {
            if (orientation != dir || !IsStanding) return false;
            if (dir == EdgeOrientation.Horizontal)
                return uy == startY && ux >= startX && ux < startX + length;
            return ux == startX && uy >= startY && uy < startY + length;
        }
    }

    public class ExpeditionRoutePlan
    {
        public bool isValid;
        public bool requiresSea;
        public bool usesBridge;
        public bool blockedByEnemyBridge;
        public bool blockedByWallOrGate;
        public string blockingBridgeId;
        public string blockingWallId;
        public int blockingOwnerPlayerId = -1;
        public bool blockingIsGate;
        public int travelDays;
        public List<Vector2Int> pathTiles = new List<Vector2Int>();
        public string statusMessage;
    }
}
