using System;
using System.Collections.Generic;
using UnityEngine;
using ConquerorOfDimension.Data;

namespace ConquerorOfDimension.Simulation
{
    public enum TileTerrain
    {
        Ocean = 0,
        Land = 1,
        River = 2
    }

    public class WorldGridMap
    {
        public readonly int width;
        public readonly int height;
        public readonly float tileSize;
        public readonly Vector2 origin;

        private readonly TileTerrain[,] terrain;
        private readonly int[,] regionIds;
        private readonly SettlementInstance[,] settlements;
        private readonly Dictionary<int, Region> regionLookup = new Dictionary<int, Region>();
        private readonly Dictionary<int, HashSet<int>> adjacency = new Dictionary<int, HashSet<int>>();

        public WorldGridMap(int width, int height, float tileSize, Vector2 origin)
        {
            this.width = width;
            this.height = height;
            this.tileSize = tileSize;
            this.origin = origin;

            terrain = new TileTerrain[width, height];
            regionIds = new int[width, height];
            settlements = new SettlementInstance[width, height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    terrain[x, y] = TileTerrain.Ocean;
                    regionIds[x, y] = -1;
                }
            }
        }

        public bool InBounds(int gx, int gy) => gx >= 0 && gx < width && gy >= 0 && gy < height;

        public TileTerrain GetTerrain(int gx, int gy) => InBounds(gx, gy) ? terrain[gx, gy] : TileTerrain.Ocean;
        public void SetTerrain(int gx, int gy, TileTerrain t)
        {
            if (InBounds(gx, gy)) terrain[gx, gy] = t;
        }

        public int GetRegionIndex(int gx, int gy) => InBounds(gx, gy) ? regionIds[gx, gy] : -1;
        public void SetRegionIndex(int gx, int gy, int idx)
        {
            if (InBounds(gx, gy)) regionIds[gx, gy] = idx;
        }

        public void RegisterRegion(int idx, Region region)
        {
            regionLookup[idx] = region;
            if (!adjacency.ContainsKey(idx)) adjacency[idx] = new HashSet<int>();
        }

        public Region GetRegionByIndex(int idx)
        {
            regionLookup.TryGetValue(idx, out Region r);
            return r;
        }

        public Region GetRegionAt(int gx, int gy)
        {
            int idx = GetRegionIndex(gx, gy);
            if (idx < 0) return null;
            regionLookup.TryGetValue(idx, out Region reg);
            return reg;
        }

        public SettlementInstance GetSettlementAt(int gx, int gy)
        {
            return InBounds(gx, gy) ? settlements[gx, gy] : null;
        }

        public void BuildAdjacencyGraph()
        {
            foreach (var kvp in adjacency) kvp.Value.Clear();

            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int a = regionIds[x, y];
                    if (a < 0) continue;

                    for (int dir = 0; dir < 4; dir++)
                    {
                        int nx = x + dx[dir];
                        int ny = y + dy[dir];
                        if (!InBounds(nx, ny)) continue;

                        int b = regionIds[nx, ny];
                        if (b >= 0 && b != a)
                        {
                            AddAdjacency(a, b);
                            continue;
                        }

                        // Arada 1 veya 2 karelik nehir varsa nehrin karşı yakasındaki bölge de komşu sayılır
                        if (terrain[nx, ny] == TileTerrain.River)
                        {
                            for (int step = 2; step <= 3; step++)
                            {
                                int rx = x + dx[dir] * step;
                                int ry = y + dy[dir] * step;
                                if (!InBounds(rx, ry)) break;
                                if (terrain[rx, ry] == TileTerrain.Ocean) break;
                                int c = regionIds[rx, ry];
                                if (c >= 0 && c != a)
                                {
                                    AddAdjacency(a, c);
                                    break;
                                }
                            }
                        }
                    }
                }
            }
        }

        private void AddAdjacency(int a, int b)
        {
            if (!adjacency.ContainsKey(a)) adjacency[a] = new HashSet<int>();
            if (!adjacency.ContainsKey(b)) adjacency[b] = new HashSet<int>();
            adjacency[a].Add(b);
            adjacency[b].Add(a);
        }

        public bool AreRegionsAdjacent(int regionIdxA, int regionIdxB)
        {
            return adjacency.TryGetValue(regionIdxA, out HashSet<int> set) && set.Contains(regionIdxB);
        }

        /// <summary>
        /// İki bölge arasında deniz (Ocean) aşmadan kara/nehir üzerinden ulaşım olup olmadığını kontrol eder.
        /// </summary>
        public bool RequiresSeaCrossing(int regionIdxA, int regionIdxB)
        {
            if (regionIdxA < 0 || regionIdxB < 0 || regionIdxA == regionIdxB) return false;

            HashSet<int> visited = new HashSet<int>();
            Queue<int> q = new Queue<int>();
            visited.Add(regionIdxA);
            q.Enqueue(regionIdxA);

            while (q.Count > 0)
            {
                int cur = q.Dequeue();
                if (cur == regionIdxB) return false;

                if (!adjacency.TryGetValue(cur, out HashSet<int> neighbors)) continue;
                foreach (int n in neighbors)
                {
                    if (visited.Add(n)) q.Enqueue(n);
                }
            }

            return true;
        }

        public bool IsRegionAdjacentToPlayer(int candidateRegionIdx, int playerId)
        {
            if (!adjacency.TryGetValue(candidateRegionIdx, out HashSet<int> neighbors)) return false;
            foreach (int nIdx in neighbors)
            {
                Region nr = GetRegionByIndex(nIdx);
                if (nr != null && nr.ownerPlayerID == playerId) return true;
            }
            return false;
        }

        public bool HasAnyUnownedAdjacentRegionForPlayer(int playerId)
        {
            foreach (var kvp in regionLookup)
            {
                Region r = kvp.Value;
                if (r != null && !r.isSelected && IsRegionAdjacentToPlayer(kvp.Key, playerId))
                {
                    return true;
                }
            }
            return false;
        }

        public Vector2Int WorldToGrid(Vector3 worldPos)
        {
            int gx = Mathf.FloorToInt((worldPos.x - origin.x) / tileSize);
            int gy = Mathf.FloorToInt((worldPos.y - origin.y) / tileSize);
            return new Vector2Int(gx, gy);
        }

        public Vector3 GridCellCenterToWorld(int gx, int gy)
        {
            return new Vector3(
                origin.x + (gx + 0.5f) * tileSize,
                origin.y + (gy + 0.5f) * tileSize,
                0f
            );
        }

        public Vector3 GridFootprintCenterToWorld(int gx, int gy, int w, int h)
        {
            return new Vector3(
                origin.x + (gx + w * 0.5f) * tileSize,
                origin.y + (gy + h * 0.5f) * tileSize,
                0f
            );
        }

        public void EvaluateFootprintGeography(int gx, int gy, int w, int h, out bool hasCoast, out bool hasRiver)
        {
            hasCoast = false;
            hasRiver = false;

            for (int y = gy - 1; y <= gy + h; y++)
            {
                for (int x = gx - 1; x <= gx + w; x++)
                {
                    bool inside = (x >= gx && x < gx + w && y >= gy && y < gy + h);
                    if (inside) continue;

                    bool isCorner = (x < gx || x >= gx + w) && (y < gy || y >= gy + h);
                    if (isCorner) continue;

                    TileTerrain t = GetTerrain(x, y);
                    if (t == TileTerrain.Ocean) hasCoast = true;
                    else if (t == TileTerrain.River) hasRiver = true;
                }
            }
        }

        public bool CanPlaceSettlement(SettlementDefinitionSO def, int gx, int gy, int playerId, out Region primaryRegion, out bool hasCoast, out bool hasRiver, out string reason)
        {
            primaryRegion = null;
            hasCoast = false;
            hasRiver = false;

            if (def == null)
            {
                reason = L.T("Invalid settlement definition.", "Geçersiz yerleşke tanımı.");
                return false;
            }

            if (!InBounds(gx, gy) || !InBounds(gx + def.gridWidth - 1, gy + def.gridHeight - 1))
            {
                reason = L.T("Out of map bounds.", "Harita sınırları dışında.");
                return false;
            }

            for (int dy = 0; dy < def.gridHeight; dy++)
            {
                for (int dx = 0; dx < def.gridWidth; dx++)
                {
                    int cx = gx + dx;
                    int cy = gy + dy;

                    if (terrain[cx, cy] != TileTerrain.Land)
                    {
                        reason = L.T("Must be placed on land tiles.", "Yalnızca kara karelerine yerleştirilebilir.");
                        return false;
                    }

                    if (settlements[cx, cy] != null)
                    {
                        reason = L.T("Tiles already occupied by another settlement.", "Bu kareler başka bir yerleşke tarafından dolu.");
                        return false;
                    }

                    Region r = GetRegionAt(cx, cy);
                    if (r == null || r.ownerPlayerID != playerId)
                    {
                        reason = L.T("All tiles must belong to your territory.", "Tüm kareler sizin bölgenize ait olmalıdır.");
                        return false;
                    }

                    if (primaryRegion == null) primaryRegion = r;
                    else if (primaryRegion != r)
                    {
                        reason = L.T("Cannot straddle across region borders.", "Yerleşke iki farklı bölgenin sınırına taşamaz.");
                        return false;
                    }
                }
            }

            EvaluateFootprintGeography(gx, gy, def.gridWidth, def.gridHeight, out hasCoast, out hasRiver);

            if (def.requiresCoast && !hasCoast)
            {
                reason = L.T("Harbor must touch sea/ocean water!", "Liman doğrudan deniz/su kenarına yerleştirilmelidir!");
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public SettlementInstance PlaceSettlement(SettlementDefinitionSO def, int gx, int gy, int playerId, string settlementId, out Region primaryRegion, out string reason)
        {
            if (!CanPlaceSettlement(def, gx, gy, playerId, out primaryRegion, out bool hasCoast, out bool hasRiver, out reason))
            {
                return null;
            }

            SettlementInstance instance = new SettlementInstance(
                settlementId,
                playerId,
                primaryRegion.regionId,
                def,
                gx,
                gy,
                hasRiver,
                hasCoast
            );

            for (int dy = 0; dy < def.gridHeight; dy++)
            {
                for (int dx = 0; dx < def.gridWidth; dx++)
                {
                    settlements[gx + dx, gy + dy] = instance;
                }
            }

            primaryRegion.Settlements.Add(instance);
            if (def.settlementType == SettlementType.Capital)
            {
                primaryRegion.isCapital = true;
            }
            primaryRegion.RefreshMapLabel();

            return instance;
        }
    }
}
