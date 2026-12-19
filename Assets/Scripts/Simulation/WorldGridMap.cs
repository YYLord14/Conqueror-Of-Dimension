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

        public readonly List<MapBridgeInstance> bridges = new List<MapBridgeInstance>();
        public readonly List<MapWallEdgeSegment> mapWallEdges = new List<MapWallEdgeSegment>();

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
            return CanPlaceSettlement(def, gx, gy, playerId, false, out primaryRegion, out hasCoast, out hasRiver, out reason);
        }

        public bool CanPlaceSettlement(SettlementDefinitionSO def, int gx, int gy, int playerId, bool rotated, out Region primaryRegion, out bool hasCoast, out bool hasRiver, out string reason)
        {
            primaryRegion = null;
            hasCoast = false;
            hasRiver = false;

            if (def == null)
            {
                reason = L.T("Invalid settlement definition.", "Geçersiz yerleşke tanımı.");
                return false;
            }

            bool isHarbor = def.settlementType == SettlementType.Harbor;
            int w = (isHarbor && rotated) ? def.gridHeight : def.gridWidth;
            int h = (isHarbor && rotated) ? def.gridWidth : def.gridHeight;

            if (!InBounds(gx, gy) || !InBounds(gx + w - 1, gy + h - 1))
            {
                reason = L.T("Out of map bounds.", "Harita sınırları dışında.");
                return false;
            }

            if (isHarbor)
            {
                // Liman: 1 karesi oyuncunun karasında, 1 karesi deniz suyunda olmalı (R ile döner)
                int landCount = 0;
                int oceanCount = 0;
                for (int dy = 0; dy < h; dy++)
                {
                    for (int dx = 0; dx < w; dx++)
                    {
                        int cx = gx + dx;
                        int cy = gy + dy;
                        if (settlements[cx, cy] != null || GetBridgeAt(cx, cy) != null)
                        {
                            reason = L.T("Tiles already occupied.", "Bu kareler dolu.");
                            return false;
                        }

                        TileTerrain tt = terrain[cx, cy];
                        if (tt == TileTerrain.Land)
                        {
                            Region r = GetRegionAt(cx, cy);
                            if (r == null || r.ownerPlayerID != playerId)
                            {
                                reason = L.T("Land tile of Harbor must belong to your territory.", "Limanın kara karesi sizin bölgenizde olmalıdır.");
                                return false;
                            }
                            primaryRegion = r;
                            landCount++;
                        }
                        else if (tt == TileTerrain.Ocean)
                        {
                            oceanCount++;
                        }
                        else
                        {
                            reason = L.T("Harbor needs 1 land tile and 1 sea tile.", "Liman 1 kara ve 1 deniz karesine kurulmalıdır.");
                            return false;
                        }
                    }
                }

                if (landCount != 1 || oceanCount != 1)
                {
                    reason = L.T("Harbor must have 1 tile on your land and 1 tile on sea!", "Limanın 1 karesi karada, 1 karesi suda olmalıdır!");
                    return false;
                }

                EvaluateFootprintGeography(gx, gy, w, h, out _, out hasRiver);
                hasCoast = true;
                reason = string.Empty;
                return true;
            }

            for (int dy = 0; dy < h; dy++)
            {
                for (int dx = 0; dx < w; dx++)
                {
                    int cx = gx + dx;
                    int cy = gy + dy;

                    if (terrain[cx, cy] != TileTerrain.Land)
                    {
                        reason = L.T("Must be placed on land tiles.", "Yalnızca kara karelerine yerleştirilebilir.");
                        return false;
                    }

                    if (settlements[cx, cy] != null || GetBridgeAt(cx, cy) != null)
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

            EvaluateFootprintGeography(gx, gy, w, h, out hasCoast, out hasRiver);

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
            return PlaceSettlement(def, gx, gy, playerId, settlementId, false, out primaryRegion, out reason);
        }

        public SettlementInstance PlaceSettlement(SettlementDefinitionSO def, int gx, int gy, int playerId, string settlementId, bool rotated, out Region primaryRegion, out string reason)
        {
            if (!CanPlaceSettlement(def, gx, gy, playerId, rotated, out primaryRegion, out bool hasCoast, out bool hasRiver, out reason))
            {
                return null;
            }

            bool isHarbor = def.settlementType == SettlementType.Harbor;
            int w = (isHarbor && rotated) ? def.gridHeight : def.gridWidth;
            int h = (isHarbor && rotated) ? def.gridWidth : def.gridHeight;

            SettlementInstance instance = new SettlementInstance(
                settlementId,
                playerId,
                primaryRegion.regionId,
                def,
                gx,
                gy,
                hasRiver,
                hasCoast,
                w,
                h
            );

            for (int dy = 0; dy < h; dy++)
            {
                for (int dx = 0; dx < w; dx++)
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

        // ==================== KÖPRÜ (1x4 / 4x1) SİSTEMİ ====================

        public MapBridgeInstance GetBridgeAt(int gx, int gy)
        {
            for (int i = 0; i < bridges.Count; i++)
            {
                if (bridges[i] != null && bridges[i].ContainsCell(gx, gy))
                    return bridges[i];
            }
            return null;
        }

        public bool CanPlaceBridge(int gx, int gy, bool horizontal, int playerId, out string regIdA, out string regIdB, out string reason)
        {
            regIdA = string.Empty;
            regIdB = string.Empty;

            int w = horizontal ? 4 : 1;
            int h = horizontal ? 1 : 4;

            if (!InBounds(gx, gy) || !InBounds(gx + w - 1, gy + h - 1))
            {
                reason = L.T("Bridge out of map bounds.", "Köprü harita sınırları dışında.");
                return false;
            }

            int landCount = 0;
            int waterCount = 0;
            bool allLandOwnedByPlayer = true;

            for (int dy = 0; dy < h; dy++)
            {
                for (int dx = 0; dx < w; dx++)
                {
                    int cx = gx + dx;
                    int cy = gy + dy;

                    if (settlements[cx, cy] != null || GetBridgeAt(cx, cy) != null)
                    {
                        reason = L.T("Tiles already occupied.", "Bu kareler dolu.");
                        return false;
                    }

                    TileTerrain t = terrain[cx, cy];
                    if (t == TileTerrain.River || t == TileTerrain.Ocean)
                    {
                        waterCount++;
                    }
                    else if (t == TileTerrain.Land)
                    {
                        landCount++;
                        Region r = GetRegionAt(cx, cy);
                        if (r == null || r.ownerPlayerID != playerId)
                        {
                            allLandOwnedByPlayer = false;
                        }
                        else
                        {
                            if (string.IsNullOrEmpty(regIdA)) regIdA = r.regionId;
                            else if (r.regionId != regIdA && string.IsNullOrEmpty(regIdB)) regIdB = r.regionId;
                        }
                    }
                }
            }

            // İki ucu karaya basmalı (ör. Kara - Su - Su - Kara veya Kara - Su - Kara - Kara)
            int endX = horizontal ? gx + 3 : gx;
            int endY = horizontal ? gy : gy + 3;
            bool startOnLand = terrain[gx, gy] == TileTerrain.Land;
            bool endOnLand = terrain[endX, endY] == TileTerrain.Land;

            if (waterCount < 1)
            {
                reason = L.T("Bridge must cross river or narrow sea channel.", "Köprü nehir veya dar deniz geçidinin üzerinden geçmelidir.");
                return false;
            }

            if (landCount < 2 || !startOnLand || !endOnLand)
            {
                reason = L.T("Both ends of the bridge must sit on land (min 2 land tiles).", "Köprünün her iki ucu karaya temas etmelidir (en az 2 kara karesi).");
                return false;
            }

            if (!allLandOwnedByPlayer)
            {
                reason = L.T("Both sides of the bridge must belong to your territory!", "Köprünün her 2 tarafı da aynı oyuncunun (sizin) toprağı olmalıdır!");
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public MapBridgeInstance PlaceBridge(int gx, int gy, bool horizontal, int playerId, string bridgeId, out string reason)
        {
            if (!CanPlaceBridge(gx, gy, horizontal, playerId, out string rA, out string rB, out reason))
                return null;

            MapBridgeInstance bridge = new MapBridgeInstance
            {
                bridgeId = bridgeId,
                ownerPlayerId = playerId,
                originX = gx,
                originY = gy,
                width = horizontal ? 4 : 1,
                height = horizontal ? 1 : 4,
                regionIdA = rA,
                regionIdB = rB
            };
            bridges.Add(bridge);
            return bridge;
        }

        // ==================== HARİTA ÇİZGİ SUR & KAPI SİSTEMİ ====================

        public void WorldPosToNearestUnitEdge(Vector3 worldPos, out int ux, out int uy, out EdgeOrientation orientation)
        {
            float fx = (worldPos.x - origin.x) / tileSize;
            float fy = (worldPos.y - origin.y) / tileSize;

            int nearY = Mathf.RoundToInt(fy);
            int nearX = Mathf.RoundToInt(fx);
            float distToHoriz = Mathf.Abs(fy - nearY);
            float distToVert = Mathf.Abs(fx - nearX);

            if (distToHoriz <= distToVert)
            {
                orientation = EdgeOrientation.Horizontal;
                ux = Mathf.Clamp(Mathf.FloorToInt(fx), 0, width - 1);
                uy = Mathf.Clamp(nearY, 0, height);
            }
            else
            {
                orientation = EdgeOrientation.Vertical;
                ux = Mathf.Clamp(nearX, 0, width);
                uy = Mathf.Clamp(Mathf.FloorToInt(fy), 0, height - 1);
            }
        }

        public MapWallEdgeSegment GetUnitEdgeSegment(int ux, int uy, EdgeOrientation dir)
        {
            for (int i = 0; i < mapWallEdges.Count; i++)
            {
                MapWallEdgeSegment seg = mapWallEdges[i];
                if (seg != null && seg.CoversUnitEdge(ux, uy, dir))
                    return seg;
            }
            return null;
        }

        public MapWallEdgeSegment GetEdgeBetweenCells(int ax, int ay, int bx, int by)
        {
            if (bx == ax + 1 && by == ay) return GetUnitEdgeSegment(bx, ay, EdgeOrientation.Vertical);
            if (bx == ax - 1 && by == ay) return GetUnitEdgeSegment(ax, ay, EdgeOrientation.Vertical);
            if (by == ay + 1 && bx == ax) return GetUnitEdgeSegment(ax, by, EdgeOrientation.Horizontal);
            if (by == ay - 1 && bx == ax) return GetUnitEdgeSegment(ax, ay, EdgeOrientation.Horizontal);
            return null;
        }

        public bool CanPlaceMapWall(WallDefinitionSO def, int startX, int startY, EdgeOrientation dir, int playerId, out string reason)
        {
            if (def == null)
            {
                reason = L.T("Invalid wall.", "Geçersiz sur tanımı.");
                return false;
            }

            int len = Mathf.Max(1, def.gridLengthUnits);
            bool anyOwnLand = false;

            for (int i = 0; i < len; i++)
            {
                int ux = dir == EdgeOrientation.Horizontal ? startX + i : startX;
                int uy = dir == EdgeOrientation.Vertical ? startY + i : startY;

                int c1x = ux;
                int c1y = uy;
                int c2x = dir == EdgeOrientation.Horizontal ? ux : ux - 1;
                int c2y = dir == EdgeOrientation.Horizontal ? uy - 1 : uy;

                bool c1Land = InBounds(c1x, c1y) && terrain[c1x, c1y] == TileTerrain.Land;
                bool c2Land = InBounds(c2x, c2y) && terrain[c2x, c2y] == TileTerrain.Land;

                if (!c1Land && !c2Land)
                {
                    reason = L.T("Walls/gates must sit on land edges.", "Sur ve kapılar kara karelerinin kenarına yerleştirilmelidir.");
                    return false;
                }

                Region r1 = InBounds(c1x, c1y) ? GetRegionAt(c1x, c1y) : null;
                Region r2 = InBounds(c2x, c2y) ? GetRegionAt(c2x, c2y) : null;

                bool ownsHere = (r1 != null && r1.ownerPlayerID == playerId) || (r2 != null && r2.ownerPlayerID == playerId);
                if (!ownsHere)
                {
                    reason = L.T("Walls/gates must be placed in your own territory.", "Sur ve kapılar kendi bölgenize yerleştirilmelidir.");
                    return false;
                }
                anyOwnLand = true;

                MapWallEdgeSegment existing = GetUnitEdgeSegment(ux, uy, dir);
                if (existing != null)
                {
                    if (!def.isGate || existing.IsGate || existing.ownerPlayerId != playerId)
                    {
                        reason = L.T("An existing wall/gate blocks this edge.", "Bu kenarda zaten bir sur veya kapı var.");
                        return false;
                    }
                }
            }

            if (!anyOwnLand)
            {
                reason = L.T("Place inside your territory.", "Kendi bölgenize yerleştirin.");
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public MapWallEdgeSegment PlaceMapWall(WallDefinitionSO def, int startX, int startY, EdgeOrientation dir, int playerId, string wallId, out string reason)
        {
            if (!CanPlaceMapWall(def, startX, startY, dir, playerId, out reason))
                return null;

            int len = Mathf.Max(1, def.gridLengthUnits);

            // Eğer kapı mevcut duvarın üzerine konuyorsa, kapsanan duvar parçalarını temizle
            if (def.isGate)
            {
                for (int i = 0; i < len; i++)
                {
                    int ux = dir == EdgeOrientation.Horizontal ? startX + i : startX;
                    int uy = dir == EdgeOrientation.Vertical ? startY + i : startY;
                    MapWallEdgeSegment existing = GetUnitEdgeSegment(ux, uy, dir);
                    if (existing != null && !existing.IsGate && existing.ownerPlayerId == playerId)
                    {
                        mapWallEdges.Remove(existing);
                    }
                }
            }

            MapWallEdgeSegment seg = new MapWallEdgeSegment
            {
                wallId = wallId,
                ownerPlayerId = playerId,
                definition = def,
                startX = startX,
                startY = startY,
                orientation = dir,
                length = len,
                currentHealth = def.maxHealth
            };
            mapWallEdges.Add(seg);
            return seg;
        }

        public void CleanupDestroyedWalls()
        {
            mapWallEdges.RemoveAll(w => w == null || !w.IsStanding);
        }

        // ==================== EN KISA SEFER ROTASI HESAPLAMA ====================

        public Vector2Int GetRegionAnchorCell(Region r)
        {
            if (r == null) return new Vector2Int(width / 2, height / 2);
            if (r.Settlements.Count > 0 && r.Settlements[0] != null)
            {
                SettlementInstance s = r.Settlements[0];
                return new Vector2Int(s.originX + s.width / 2, s.originY + s.height / 2);
            }

            Vector2Int best = new Vector2Int(width / 2, height / 2);
            float bestDist = float.MaxValue;
            Vector2 centerGrid = WorldToGrid(r.transform.position);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (GetRegionIndex(x, y) != r.regionIndex || terrain[x, y] != TileTerrain.Land) continue;
                    float d = (x - centerGrid.x) * (x - centerGrid.x) + (y - centerGrid.y) * (y - centerGrid.y);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = new Vector2Int(x, y);
                    }
                }
            }
            return best;
        }

        public ExpeditionRoutePlan FindExpeditionRoute(
            SettlementInstance sourceSettlement,
            Region targetRegion,
            PlayerState sender,
            Func<int, PlayerState> getPlayer,
            bool preferSeaRoute)
        {
            ExpeditionRoutePlan plan = new ExpeditionRoutePlan();
            if (sourceSettlement == null || targetRegion == null || sender == null)
            {
                plan.isValid = false;
                plan.statusMessage = L.T("Invalid source or target.", "Geçersiz başlangıç veya hedef.");
                return plan;
            }

            Vector2Int start = new Vector2Int(
                Mathf.Clamp(sourceSettlement.originX + sourceSettlement.width / 2, 0, width - 1),
                Mathf.Clamp(sourceSettlement.originY + sourceSettlement.height / 2, 0, height - 1));
            Vector2Int goal = GetRegionAnchorCell(targetRegion);

            if (!preferSeaRoute)
            {
                // 1. Geçiş: Engellere (duvar, izinsiz kapı, izinsiz köprü) takılmayan açık kara/köprü rotası
                if (TryRunTileDijkstra(start, goal, sender, getPlayer, allowEnemyBridges: false, allowBreakWalls: false,
                    out List<Vector2Int> cleanPath, out bool usesBridge, out _, out _))
                {
                    plan.isValid = true;
                    plan.usesBridge = usesBridge;
                    plan.pathTiles = cleanPath;
                    plan.statusMessage = usesBridge
                        ? L.T("Clear route via Bridge!", "Köprü üzerinden açık rota bulundu!")
                        : L.T("Clear land route found!", "Açık kara rotası bulundu!");
                    return plan;
                }

                // 2. Geçiş: Başkasının köprüsünden izinle geçebilecek rota var mı?
                if (TryRunTileDijkstra(start, goal, sender, getPlayer, allowEnemyBridges: true, allowBreakWalls: false,
                    out List<Vector2Int> bridgePath, out bool bUsed, out MapBridgeInstance reqBridge, out _))
                {
                    plan.isValid = true;
                    plan.usesBridge = bUsed;
                    plan.blockedByEnemyBridge = reqBridge != null;
                    plan.blockingBridgeId = reqBridge != null ? reqBridge.bridgeId : string.Empty;
                    plan.blockingOwnerPlayerId = reqBridge != null ? reqBridge.ownerPlayerId : -1;
                    plan.pathTiles = bridgePath;
                    plan.statusMessage = L.T("Route crosses another player's Bridge. Request bridge passage or use Sea!",
                        "Rota başka bir oyuncunun köprüsünden geçiyor. Köprü izni isteyebilir veya Denizden gidebilirsiniz!");
                    return plan;
                }

                // 3. Geçiş: Yolu kapatan duvar/kapı var mı? (Önce kapıları tercih et!)
                if (TryRunTileDijkstra(start, goal, sender, getPlayer, allowEnemyBridges: true, allowBreakWalls: true,
                    out List<Vector2Int> siegePath, out bool sBridge, out MapBridgeInstance sReqBridge, out MapWallEdgeSegment hitWall))
                {
                    plan.isValid = true;
                    plan.usesBridge = sBridge;
                    if (sReqBridge != null)
                    {
                        plan.blockedByEnemyBridge = true;
                        plan.blockingBridgeId = sReqBridge.bridgeId;
                        plan.blockingOwnerPlayerId = sReqBridge.ownerPlayerId;
                    }
                    if (hitWall != null)
                    {
                        plan.blockedByWallOrGate = true;
                        plan.blockingWallId = hitWall.wallId;
                        plan.blockingIsGate = hitWall.IsGate;
                        plan.blockingOwnerPlayerId = hitWall.ownerPlayerId;
                        plan.statusMessage = hitWall.IsGate
                            ? L.T("Path is blocked by a Gate! Request passage or siege it with Machines.",
                                "Yol üzerinde Kapı engeli var! Geçiş izni isteyin veya Makinelerle kırın.")
                            : L.T("Path is blocked by a Wall! Only Siege Machines can breach walls.",
                                "Yol üzerinde Sur engeli var! Yalnızca Kuşatma Makineleri duvarları yıkabilir.");
                    }
                    plan.pathTiles = siegePath;
                    return plan;
                }
            }

            // 4. Seçenek: Deniz yolu (veya oyuncu özellikle Denizden Git seçtiyse)
            if (TryRunSeaPath(start, goal, out List<Vector2Int> seaPath))
            {
                plan.isValid = true;
                plan.requiresSea = true;
                plan.pathTiles = seaPath;
                plan.statusMessage = L.T("Sea route via Transport Ships.", "Taşıma Gemileri ile deniz rotası.");
                return plan;
            }

            plan.isValid = false;
            plan.statusMessage = L.T("No reachable path found.", "Ulaşılabilir rota bulunamadı.");
            return plan;
        }

        private bool TryRunTileDijkstra(
            Vector2Int start,
            Vector2Int goal,
            PlayerState sender,
            Func<int, PlayerState> getPlayer,
            bool allowEnemyBridges,
            bool allowBreakWalls,
            out List<Vector2Int> path,
            out bool usesBridge,
            out MapBridgeInstance firstBlockedBridge,
            out MapWallEdgeSegment firstBlockedWall)
        {
            path = new List<Vector2Int>();
            usesBridge = false;
            firstBlockedBridge = null;
            firstBlockedWall = null;

            int[,] bestCost = new int[width, height];
            Vector2Int[,] parent = new Vector2Int[width, height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bestCost[x, y] = int.MaxValue;
                    parent[x, y] = new Vector2Int(-1, -1);
                }
            }

            List<Vector2Int> open = new List<Vector2Int>();
            bestCost[start.x, start.y] = 0;
            open.Add(start);

            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            while (open.Count > 0)
            {
                int minIdx = 0;
                int minVal = bestCost[open[0].x, open[0].y];
                for (int i = 1; i < open.Count; i++)
                {
                    int v = bestCost[open[i].x, open[i].y];
                    if (v < minVal) { minVal = v; minIdx = i; }
                }

                Vector2Int cur = open[minIdx];
                open.RemoveAt(minIdx);

                if (cur == goal)
                {
                    Vector2Int step = goal;
                    while (step.x >= 0)
                    {
                        path.Add(step);
                        if (step == start) break;
                        step = parent[step.x, step.y];
                    }
                    path.Reverse();

                    for (int i = 0; i < path.Count; i++)
                    {
                        Vector2Int p = path[i];
                        if (terrain[p.x, p.y] == TileTerrain.River || terrain[p.x, p.y] == TileTerrain.Ocean)
                        {
                            MapBridgeInstance br = GetBridgeAt(p.x, p.y);
                            if (br != null)
                            {
                                usesBridge = true;
                                if (firstBlockedBridge == null && !CanSenderUseBridge(br, sender, getPlayer))
                                    firstBlockedBridge = br;
                            }
                        }

                        if (i > 0)
                        {
                            MapWallEdgeSegment seg = GetEdgeBetweenCells(path[i - 1].x, path[i - 1].y, p.x, p.y);
                            if (seg != null && seg.IsStanding && !CanSenderPassWallEdge(seg, sender, getPlayer))
                            {
                                if (firstBlockedWall == null) firstBlockedWall = seg;
                            }
                        }
                    }
                    return true;
                }

                for (int d = 0; d < 4; d++)
                {
                    int nx = cur.x + dx[d];
                    int ny = cur.y + dy[d];
                    if (!InBounds(nx, ny)) continue;

                    TileTerrain nt = terrain[nx, ny];
                    int stepCost = 1;

                    if (nt == TileTerrain.River || nt == TileTerrain.Ocean)
                    {
                        MapBridgeInstance br = GetBridgeAt(nx, ny);
                        if (br == null) continue;
                        if (!CanSenderUseBridge(br, sender, getPlayer))
                        {
                            if (!allowEnemyBridges) continue;
                            stepCost += 120;
                        }
                    }

                    MapWallEdgeSegment wallSeg = GetEdgeBetweenCells(cur.x, cur.y, nx, ny);
                    if (wallSeg != null && wallSeg.IsStanding && !CanSenderPassWallEdge(wallSeg, sender, getPlayer))
                    {
                        if (!allowBreakWalls) continue;
                        // Kapıları düz surlara göre önceliklendir
                        stepCost += wallSeg.IsGate ? 350 : 900;
                    }

                    int newCost = bestCost[cur.x, cur.y] + stepCost;
                    if (newCost < bestCost[nx, ny])
                    {
                        bestCost[nx, ny] = newCost;
                        parent[nx, ny] = cur;
                        if (!open.Contains(new Vector2Int(nx, ny))) open.Add(new Vector2Int(nx, ny));
                    }
                }
            }

            return false;
        }

        private bool TryRunSeaPath(Vector2Int start, Vector2Int goal, out List<Vector2Int> path)
        {
            path = new List<Vector2Int>();
            int[,] dist = new int[width, height];
            Vector2Int[,] parent = new Vector2Int[width, height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    dist[x, y] = int.MaxValue;
                    parent[x, y] = new Vector2Int(-1, -1);
                }
            }

            Queue<Vector2Int> q = new Queue<Vector2Int>();
            dist[start.x, start.y] = 0;
            q.Enqueue(start);

            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            while (q.Count > 0)
            {
                Vector2Int cur = q.Dequeue();
                if (cur == goal)
                {
                    Vector2Int step = goal;
                    while (step.x >= 0)
                    {
                        path.Add(step);
                        if (step == start) break;
                        step = parent[step.x, step.y];
                    }
                    path.Reverse();
                    return true;
                }

                for (int d = 0; d < 4; d++)
                {
                    int nx = cur.x + dx[d];
                    int ny = cur.y + dy[d];
                    if (!InBounds(nx, ny) || dist[nx, ny] != int.MaxValue) continue;
                    if (terrain[cur.x, cur.y] == TileTerrain.Land && terrain[nx, ny] == TileTerrain.Land)
                    {
                        MapWallEdgeSegment wallSeg = GetEdgeBetweenCells(cur.x, cur.y, nx, ny);
                        if (wallSeg != null && wallSeg.IsStanding && !wallSeg.IsGate) continue;
                    }
                    dist[nx, ny] = dist[cur.x, cur.y] + 1;
                    parent[nx, ny] = cur;
                    q.Enqueue(new Vector2Int(nx, ny));
                }
            }
            return false;
        }

        private static bool CanSenderUseBridge(MapBridgeInstance br, PlayerState sender, Func<int, PlayerState> getPlayer)
        {
            if (br == null || sender == null) return false;
            if (br.ownerPlayerId == sender.playerId) return true;
            if (sender.approvedBridgeIds.Contains(br.bridgeId)) return true;
            PlayerState owner = getPlayer != null ? getPlayer(br.ownerPlayerId) : null;
            return owner != null && (sender.IsAlliedWith(owner) || sender.HasMilitaryAccessTo(owner));
        }

        private static bool CanSenderPassWallEdge(MapWallEdgeSegment seg, PlayerState sender, Func<int, PlayerState> getPlayer)
        {
            if (seg == null || !seg.IsStanding) return true;
            // Kapı yoksa kimse geçemez!
            if (!seg.IsGate) return false;

            if (sender == null) return false;
            if (seg.ownerPlayerId == sender.playerId) return true;
            if (sender.approvedGateIds.Contains(seg.wallId)) return true;
            PlayerState owner = getPlayer != null ? getPlayer(seg.ownerPlayerId) : null;
            return owner != null && (sender.IsAlliedWith(owner) || sender.HasMilitaryAccessTo(owner));
        }
    }
}
