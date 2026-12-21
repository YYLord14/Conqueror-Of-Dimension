using System.Collections.Generic;
using UnityEngine;
using ConquerorOfDimension;
using ConquerorOfDimension.Managers;
using ConquerorOfDimension.Networking;
using ConquerorOfDimension.Simulation;
using ConquerorOfDimension.Visuals;

public class DraftManager : MonoBehaviour
{
    public static DraftManager Instance;

    [Header("Draft Ayarları")]
    [SerializeField] private int totalPlayers = 4;
    [SerializeField] private int maxRegionsPerPlayer = 4;

    private static readonly Color[] InkBorderPalette =
    {
        new Color(0.82f, 0.14f, 0.16f, 1f), // P1: Kırmızı
        new Color(0.12f, 0.35f, 0.80f, 1f), // P2: Mavi
        new Color(0.12f, 0.56f, 0.24f, 1f), // P3: Yeşil
        new Color(0.78f, 0.48f, 0.06f, 1f), // P4: Turuncu/Kehribar
        new Color(0.52f, 0.16f, 0.70f, 1f), // P5: Mor
        new Color(0.06f, 0.55f, 0.58f, 1f), // P6: Turkuaz
        new Color(0.48f, 0.25f, 0.14f, 1f), // P7: Kahverengi
        new Color(0.24f, 0.24f, 0.27f, 1f), // P8: Koyu Gri
        new Color(0.92f, 0.78f, 0.08f, 1f), // Sarı
        new Color(0.90f, 0.34f, 0.62f, 1f)  // Pembe
    };

    private int currentTurnPlayerID = 0;
    private bool isDraftFinished = false;
    private Dictionary<int, int> playerRegionCounts = new Dictionary<int, int>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        if (RoomSettings.Instance != null)
        {
            totalPlayers = Mathf.Clamp(RoomSettings.Instance.maxPlayers, 2, 8);
            maxRegionsPerPlayer = Mathf.Max(1, RoomSettings.Instance.regionsPerPlayerInDraft);
        }

        for (int i = 0; i < totalPlayers; i++)
        {
            playerRegionCounts[i] = 0;
        }
    }

    private void Start()
    {
        if (GamePhaseManager.Instance != null && GamePhaseManager.Instance.allRegions.Count > 0)
        {
            int maxPossible = Mathf.Max(1, GamePhaseManager.Instance.allRegions.Count / totalPlayers);
            maxRegionsPerPlayer = Mathf.Min(maxRegionsPerPlayer, maxPossible);
        }
    }

    public int TotalPlayers => totalPlayers;
    public int CurrentTurnPlayerID => currentTurnPlayerID;
    public bool IsDraftFinished => isDraftFinished;

    public int GetPlayerRegionCount(int playerId)
    {
        return playerRegionCounts.TryGetValue(playerId, out int count) ? count : 0;
    }

    public Color GetPlayerColor(int playerId)
    {
        if (RoomSettings.Instance != null)
            return RoomSettings.Instance.GetPlayerColor(playerId);
        return InkBorderPalette[Mathf.Abs(playerId) % InkBorderPalette.Length];
    }

    public void OnRegionClicked(Region region)
    {
        TrySelectRegion(region, out _);
    }

    public bool TrySelectRegion(Region region, out string reason)
    {
        if (isDraftFinished || region == null)
        {
            reason = string.Empty;
            return false;
        }

        if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.IsOnline)
        {
            if (GamePhaseManager.Instance != null && GamePhaseManager.Instance.LocalPlayerId != currentTurnPlayerID)
            {
                string turnName = GamePhaseManager.Instance.GetColoredPlayerName(currentTurnPlayerID);
                reason = L.T($"It is not your turn! Turn: {turnName}", $"Şuan sıra sende değil! Sıra: {turnName}");
                return false;
            }

            NetworkGameBridge.Instance.SubmitAction(new NetActionPacket
            {
                type = (int)NetActionType.DraftSelect,
                playerId = currentTurnPlayerID,
                regionId = region.regionId
            });
            reason = string.Empty;
            return true;
        }

        return ExecuteSelectRegionAuthoritative(region, out reason);
    }

    public bool ExecuteSelectRegionAuthoritative(Region region, out string reason)
    {
        if (isDraftFinished || region == null)
        {
            reason = string.Empty;
            return false;
        }

        if (region.isSelected)
        {
            string ownerName = GamePhaseManager.Instance != null
                ? GamePhaseManager.Instance.GetColoredPlayerName(region.ownerPlayerID)
                : $"P{region.ownerPlayerID + 1}";
            reason = L.T(
                $"{region.regionName} is already owned by {ownerName}.",
                $"{region.regionName} zaten {ownerName} tarafından seçilmiş.");
            return false;
        }

        int currentCount = playerRegionCounts[currentTurnPlayerID];
        if (currentCount >= maxRegionsPerPlayer)
        {
            reason = L.T("Maximum regions reached.", "Maksimum bölge sayısına ulaşıldı.");
            return false;
        }

        // Ülke bütünlüğü kuralı: Oyuncunun >= 1 bölgesi varsa ve etrafında hala boş komşu bölge bulunuyorsa bitişik seçmek zorunda!
        WorldGridMap grid = NotebookMapBuilder.Instance != null ? NotebookMapBuilder.Instance.GridMap : null;
        if (currentCount > 0 && grid != null && region.regionIndex >= 0)
        {
            if (grid.HasAnyUnownedAdjacentRegionForPlayer(currentTurnPlayerID)
                && !grid.IsRegionAdjacentToPlayer(region.regionIndex, currentTurnPlayerID))
            {
                reason = L.T(
                    "You must pick a region bordering your own territory!",
                    "Kendi bölgene sınır bir yer seçmelisin!");
                return false;
            }
        }

        Color borderColor = GetPlayerColor(currentTurnPlayerID);
        region.SetOwner(currentTurnPlayerID, borderColor, false);

        playerRegionCounts[currentTurnPlayerID]++;
        string actorName = GamePhaseManager.Instance != null
            ? GamePhaseManager.Instance.GetColoredPlayerName(currentTurnPlayerID)
            : $"P{currentTurnPlayerID + 1}";
        reason = L.T(
            $"{actorName} claimed {region.regionName} ({playerRegionCounts[currentTurnPlayerID]}/{maxRegionsPerPlayer}).",
            $"{actorName}, {region.regionName} bölgesini aldı ({playerRegionCounts[currentTurnPlayerID]}/{maxRegionsPerPlayer}).");

        AdvanceTurn();
        GamePhaseManager.Instance?.NotifyWorldStateChanged();
        return true;
    }

    public void AutoCompleteDraft()
    {
        if (isDraftFinished || GamePhaseManager.Instance == null) return;

        List<Region> all = GamePhaseManager.Instance.allRegions;
        WorldGridMap grid = NotebookMapBuilder.Instance != null ? NotebookMapBuilder.Instance.GridMap : null;

        int safety = 0;
        while (!isDraftFinished && safety < 200)
        {
            safety++;
            Region chosen = null;

            // Önce bitişik boş bölge varsa onu seç (ülke bütünlüğü)
            if (playerRegionCounts[currentTurnPlayerID] > 0 && grid != null && grid.HasAnyUnownedAdjacentRegionForPlayer(currentTurnPlayerID))
            {
                for (int i = 0; i < all.Count; i++)
                {
                    Region r = all[i];
                    if (r != null && !r.isSelected && grid.IsRegionAdjacentToPlayer(r.regionIndex, currentTurnPlayerID))
                    {
                        chosen = r;
                        break;
                    }
                }
            }

            // İlk bölge veya etrafı dolmuşsa kalan ilk boş bölgeyi seç
            if (chosen == null)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i] != null && !all[i].isSelected)
                    {
                        chosen = all[i];
                        break;
                    }
                }
            }

            if (chosen == null) break;
            TrySelectRegion(chosen, out _);
        }

        if (!isDraftFinished)
        {
            isDraftFinished = true;
            GamePhaseManager.Instance.OnDraftCompleted();
        }
    }

    private void AdvanceTurn()
    {
        bool allDraftsCompleted = true;
        foreach (var pair in playerRegionCounts)
        {
            if (pair.Value < maxRegionsPerPlayer)
            {
                allDraftsCompleted = false;
                break;
            }
        }

        if (allDraftsCompleted || !HasAnyUnownedRegion())
        {
            isDraftFinished = true;
            GamePhaseManager.Instance?.OnDraftCompleted();
            return;
        }

        currentTurnPlayerID = (currentTurnPlayerID + 1) % totalPlayers;

        int safety = 0;
        while (playerRegionCounts[currentTurnPlayerID] >= maxRegionsPerPlayer && safety < totalPlayers)
        {
            currentTurnPlayerID = (currentTurnPlayerID + 1) % totalPlayers;
            safety++;
        }
    }

    private bool HasAnyUnownedRegion()
    {
        if (GamePhaseManager.Instance == null) return true;
        List<Region> regions = GamePhaseManager.Instance.allRegions;
        for (int i = 0; i < regions.Count; i++)
        {
            if (regions[i] != null && !regions[i].isSelected) return true;
        }
        return false;
    }
}
