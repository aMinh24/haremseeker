using System;
using System.Collections.Generic;
using DG.Tweening;
using Game.Core;
using UnityEngine;

namespace HaremSeeker.View3D
{
    /// <summary>
    /// Procedural & FBX 3D Lobby Diorama and interactive 20-Hex (10+10) Battle Arena
    /// synced to Game.Core coordinates and BattleStateSnapshot.
    /// </summary>
    public class GrayboxBackdropRig : MonoBehaviour
    {
        [Serializable]
        public struct HexTileSlot
        {
            public int x;
            public int y;
            public Transform tileTransform;
            public Vector3 topCenterLocalOffset;
            public float worldWidth;
            public MeshRenderer topRenderer;
            public int topMatIndex;
            public MeshRenderer rimRenderer;
            public int rimMatIndex;
            public Color defaultTopColor;
            public Color defaultRimColor;
        }

        [Serializable]
        public struct UnitRigSlot
        {
            public string unitId;
            public Transform rootTransform;
            public Vector3 feetLocalOffset;
            public Vector3 headLocalOffset;
        }

        public const float HexColStep = 2.08f;
        public const float HexRowStep = 1.24f;
        public const float HexFrontZOffset = HexRowStep * 0.5f; // 0.62f: seamless 20-hex grid with zero center gap
        public static readonly Vector3 TowerHexLocalPos = new Vector3(-1.5f * HexColStep, 0f, 0.5f * HexRowStep);
        private const float BattleRefVerticalFov = 38.5f;
        private const float BattleRefAspect = 9f / 16f;

        [Serializable]
        public struct CellMarkerSlot
        {
            public GameObject lv2Marker;
            public GameObject lockMarker;
            public GameObject trapMarker;
            public GameObject spiritMarker;
            public GameObject structureMarker;
        }

        [SerializeField] private Camera targetCamera;
        [SerializeField] private GameObject battleSkyBackdrop;
        [SerializeField] private Transform lobbyRoot;
        [SerializeField] private Transform battleRoot;
        [SerializeField] private Transform towerAnchor;
        [SerializeField] private Collider towerCollider;
        [SerializeField] private Transform[] lobbyHeroTransforms = new Transform[3];
        [SerializeField] private Transform[] battleAllyTransforms = new Transform[3];
        [SerializeField] private Transform[] battleEnemyTransforms = new Transform[3];
        [SerializeField] private HexTileSlot[] hexSlots = new HexTileSlot[20];
        [SerializeField] private CellMarkerSlot[] cellMarkers = new CellMarkerSlot[20];
        [SerializeField] private UnitRigSlot[] allyUnitSlots = new UnitRigSlot[6];
        [SerializeField] private UnitRigSlot[] enemyUnitSlots = new UnitRigSlot[5];
        [SerializeField] private UnitRigSlot subUnitSlot;

        private readonly List<Material> _runtimeMaterials = new List<Material>();
        private readonly Dictionary<HexCoord, int> _hexIndexByCoord = new Dictionary<HexCoord, int>();
        private readonly Dictionary<Collider, HexCoord> _coordByCollider = new Dictionary<Collider, HexCoord>();
        private readonly Dictionary<Collider, string> _unitIdByCollider = new Dictionary<Collider, string>();
        private readonly Dictionary<string, int> _unitSlotIndexById = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, Transform> _unitTransformById = new Dictionary<string, Transform>(StringComparer.Ordinal);
        private readonly Dictionary<string, UnitRigSlot> _dynamicUnitSlots = new Dictionary<string, UnitRigSlot>(StringComparer.Ordinal);
        private Mesh _hexMesh;
        private bool _inBattleView;
        private MaterialPropertyBlock _mpb;
        private Transform _debugMarkersRoot;

        public Transform TowerAnchor => towerAnchor;
        public Transform[] BattleAllyTransforms => battleAllyTransforms;
        public Transform[] BattleEnemyTransforms => battleEnemyTransforms;

        public void SetCamera(Camera cam)
        {
            targetCamera = cam;
        }

        public void SetBattleSkyBackdrop(GameObject backdrop)
        {
            battleSkyBackdrop = backdrop;
        }

        public static Vector3 HexCoordToLocalPos(HexCoord coord)
        {
            if (coord.X < 0)
            {
                int r = (-coord.X) - 1;
                float x = (r % 2 == 0) ? (coord.Y * HexColStep) : ((coord.Y + 0.5f) * HexColStep);
                float z = -HexFrontZOffset - (r * HexRowStep);
                return new Vector3(x, 0f, z);
            }
            else
            {
                int r = coord.X - 1;
                float x = (r % 2 == 0) ? ((coord.Y + 0.5f) * HexColStep) : (coord.Y * HexColStep);
                float z = HexFrontZOffset + (r * HexRowStep);
                return new Vector3(x, 0f, z);
            }
        }

        public void RebuildInEditor()
        {
            ClearChildren(transform);
            CleanupMaterials();

            _hexMesh = CreateHexPrismMesh(0.68f, 0.22f);

            GameObject lobbyObj = new GameObject("LobbyDioramaRoot");
            lobbyObj.transform.SetParent(transform, false);
            lobbyRoot = lobbyObj.transform;
            BuildLobbyDiorama(lobbyRoot);

            GameObject battleObj = new GameObject("BattleArena20HexRoot");
            battleObj.transform.SetParent(transform, false);
            battleRoot = battleObj.transform;
            BuildBattleArena20Hex(battleRoot);

            BuildLookupTables();
            ShowLobby();
        }

        private void Awake()
        {
            DG.Tweening.DOTween.SetTweensCapacity(1280, 256);
            BuildLookupTables();
        }

        private void OnDestroy()
        {
            if (targetCamera != null)
            {
                targetCamera.DOKill();
                targetCamera.transform.DOKill();
            }
            KillTransformTweens(lobbyHeroTransforms);
            KillTransformTweens(battleAllyTransforms);
            KillTransformTweens(battleEnemyTransforms);
            KillSlotTweens(allyUnitSlots);
            KillSlotTweens(enemyUnitSlots);
            foreach (var kv in _dynamicUnitSlots)
            {
                if (kv.Value.rootTransform != null) kv.Value.rootTransform.DOKill();
            }
            if (towerAnchor != null)
            {
                Transform gem = towerAnchor.Find("TowerCrystal");
                if (gem != null) gem.DOKill();
            }
            CleanupMaterials();
        }

        private static void KillTransformTweens(Transform[] list)
        {
            if (list == null) return;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] != null) list[i].DOKill();
            }
        }

        private static void KillSlotTweens(UnitRigSlot[] slots)
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].rootTransform != null) slots[i].rootTransform.DOKill();
            }
        }

        private void LateUpdate()
        {
            if (!_inBattleView || !Application.isPlaying) return;
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null) return;
            float desiredFov = ComputeBattleVerticalFov(cam.aspect);
            if (Mathf.Abs(cam.fieldOfView - desiredFov) > 0.05f)
            {
                cam.fieldOfView = desiredFov;
            }
        }

        private static float ComputeBattleVerticalFov(float aspect)
        {
            float refHalfTan = Mathf.Tan(BattleRefVerticalFov * 0.5f * Mathf.Deg2Rad) * BattleRefAspect;
            return 2f * Mathf.Atan(refHalfTan / Mathf.Max(0.35f, aspect)) * Mathf.Rad2Deg;
        }

        private void CleanupMaterials()
        {
            for (int i = 0; i < _runtimeMaterials.Count; i++)
            {
                if (_runtimeMaterials[i] != null)
                {
                    if (Application.isPlaying) Destroy(_runtimeMaterials[i]);
                    else DestroyImmediate(_runtimeMaterials[i]);
                }
            }
            _runtimeMaterials.Clear();
        }

        private void BuildLookupTables()
        {
            _hexIndexByCoord.Clear();
            _coordByCollider.Clear();
            _unitIdByCollider.Clear();
            _unitTransformById.Clear();
            _unitSlotIndexById.Clear();

            if (hexSlots != null)
            {
                for (int i = 0; i < hexSlots.Length; i++)
                {
                    var slot = hexSlots[i];
                    if (slot.tileTransform == null) continue;
                    var coord = new HexCoord(slot.x, slot.y);
                    _hexIndexByCoord[coord] = i;
                    Collider col = slot.tileTransform.GetComponent<Collider>();
                    if (col == null) col = slot.tileTransform.GetComponentInChildren<Collider>(true);
                    if (col != null) _coordByCollider[col] = coord;
                }
            }

            RegisterUnitSlots(allyUnitSlots, 0);
            RegisterUnitSlots(enemyUnitSlots, 100);
            if (towerAnchor != null && towerCollider == null)
            {
                towerCollider = towerAnchor.GetComponent<Collider>();
                if (towerCollider == null) towerCollider = towerAnchor.GetComponentInChildren<Collider>(true);
            }
            foreach (var kv in _dynamicUnitSlots)
            {
                if (kv.Value.rootTransform == null) continue;
                _unitTransformById[kv.Key] = kv.Value.rootTransform;
                Collider col = kv.Value.rootTransform.GetComponent<Collider>();
                if (col != null) _unitIdByCollider[col] = kv.Key;
            }
        }

        private void RegisterUnitSlots(UnitRigSlot[] slots, int indexOffset)
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].rootTransform == null || string.IsNullOrEmpty(slots[i].unitId)) continue;
                _unitTransformById[slots[i].unitId] = slots[i].rootTransform;
                _unitSlotIndexById[slots[i].unitId] = indexOffset + i;
                Collider col = slots[i].rootTransform.GetComponent<Collider>();
                if (col == null) col = slots[i].rootTransform.GetComponentInChildren<Collider>(true);
                if (col != null) _unitIdByCollider[col] = slots[i].unitId;
            }
        }

        public void ShowLobby()
        {
            _inBattleView = false;
            if (battleSkyBackdrop != null) battleSkyBackdrop.SetActive(false);
            if (lobbyRoot != null) lobbyRoot.gameObject.SetActive(true);
            if (battleRoot != null) battleRoot.gameObject.SetActive(false);
            ApplyCamera(new Vector3(0f, 4.15f, -10.8f), new Vector3(0f, 1.35f, 0.5f), 42f, new Color(0.36f, 0.66f, 0.92f));
            StartIdleBobs();
        }

        public void ShowBattle()
        {
            _inBattleView = true;
            BuildLookupTables();
            if (battleSkyBackdrop != null) battleSkyBackdrop.SetActive(true);
            if (lobbyRoot != null) lobbyRoot.gameObject.SetActive(false);
            if (battleRoot != null) battleRoot.gameObject.SetActive(true);
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            float aspect = cam != null ? cam.aspect : BattleRefAspect;
            ApplyCamera(new Vector3(-0.35f, 16.4f, -15.8f), new Vector3(-0.35f, 0f, -0.85f), ComputeBattleVerticalFov(aspect), new Color(0.14f, 0.21f, 0.34f));
            StartIdleBobs();
        }

        public void ShowBackdropSky()
        {
            _inBattleView = false;
            if (battleSkyBackdrop != null) battleSkyBackdrop.SetActive(false);
            if (lobbyRoot != null) lobbyRoot.gameObject.SetActive(false);
            if (battleRoot != null) battleRoot.gameObject.SetActive(false);
            ApplyCamera(new Vector3(0f, 3.6f, -8.8f), new Vector3(0f, 1.3f, 0.6f), 42f, new Color(0.10f, 0.17f, 0.30f));
        }

        public Vector3 GetHexWorldPos(HexCoord coord)
        {
            BuildLookupTablesIfEmpty();
            if (_hexIndexByCoord.TryGetValue(coord, out int idx) && hexSlots[idx].tileTransform != null)
            {
                return hexSlots[idx].tileTransform.TransformPoint(hexSlots[idx].topCenterLocalOffset);
            }
            Vector3 local = HexCoordToLocalPos(coord);
            return battleRoot != null ? battleRoot.TransformPoint(local) : local;
        }

        public Vector3 GetHexTopLocalPos(HexCoord coord)
        {
            BuildLookupTablesIfEmpty();
            if (_hexIndexByCoord.TryGetValue(coord, out int idx) && hexSlots[idx].tileTransform != null)
            {
                Vector3 worldTop = hexSlots[idx].tileTransform.TransformPoint(hexSlots[idx].topCenterLocalOffset);
                return battleRoot != null ? battleRoot.InverseTransformPoint(worldTop) : worldTop;
            }
            return HexCoordToLocalPos(coord);
        }

        public bool TryGetUnitWorldAnchors(string unitId, out Vector3 feetWorldPos, out Vector3 headWorldPos)
        {
            BuildLookupTablesIfEmpty();
            feetWorldPos = Vector3.zero;
            headWorldPos = Vector3.zero;
            if (string.IsNullOrEmpty(unitId) || !_unitTransformById.TryGetValue(unitId, out Transform t) || t == null)
                return false;

            if (_dynamicUnitSlots.TryGetValue(unitId, out UnitRigSlot dynSlot))
            {
                feetWorldPos = t.TransformPoint(dynSlot.feetLocalOffset);
                headWorldPos = t.TransformPoint(dynSlot.headLocalOffset);
                return true;
            }

            if (_unitSlotIndexById.TryGetValue(unitId, out int slotIdx))
            {
                UnitRigSlot slot = slotIdx < 100 ? allyUnitSlots[slotIdx] : enemyUnitSlots[slotIdx - 100];
                feetWorldPos = t.TransformPoint(slot.feetLocalOffset);
                headWorldPos = t.TransformPoint(slot.headLocalOffset);
                return true;
            }

            feetWorldPos = t.position;
            headWorldPos = t.position + Vector3.up * 1.6f;
            return true;
        }

        public string BuildAlignmentReport(
            BattleStateSnapshot snapshot,
            IReadOnlyList<DeploymentSlot> deploySlots,
            out float maxXzOffsetRatio)
        {
            return BuildEncounterAlignmentReport(snapshot, deploySlots, null, out maxXzOffsetRatio);
        }

        public string BuildEncounterAlignmentReport(
            BattleStateSnapshot snapshot,
            IReadOnlyList<DeploymentSlot> deploySlots,
            IReadOnlyList<EnemyDeploymentSlot> enemySlots,
            out float maxXzOffsetRatio)
        {
            BuildLookupTablesIfEmpty();
            maxXzOffsetRatio = 0f;
            float hexWidth = hexSlots != null && hexSlots.Length > 0 && hexSlots[0].worldWidth > 0.1f
                ? hexSlots[0].worldWidth
                : HexColStep;

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("UnitId | Coord | TileTopCenter (x,y,z) | UnitFeetCenter (x,y,z) | DeltaXZ | PctOfHexWidth");

            if (snapshot != null)
            {
                AppendListReport(sb, snapshot.Allies, hexWidth, ref maxXzOffsetRatio);
                AppendListReport(sb, snapshot.Enemies, hexWidth, ref maxXzOffsetRatio);
            }
            else if (deploySlots != null)
            {
                for (int i = 0; i < deploySlots.Count; i++)
                    AppendUnitCoordReport(sb, deploySlots[i].HeroId, deploySlots[i].Coord, hexWidth, ref maxXzOffsetRatio);
                IReadOnlyList<EnemyDeploymentSlot> resolvedEnemies = enemySlots ?? EnemyCatalog.CreateQuickMatchSlots();
                for (int i = 0; i < resolvedEnemies.Count; i++)
                    AppendUnitCoordReport(sb, resolvedEnemies[i].EnemyId, resolvedEnemies[i].Coord, hexWidth, ref maxXzOffsetRatio);
            }
            return sb.ToString();
        }

        private void AppendListReport(System.Text.StringBuilder sb, IReadOnlyList<BattleUnitSnapshot> units, float hexWidth, ref float maxRatio)
        {
            if (units == null) return;
            for (int i = 0; i < units.Count; i++)
            {
                if (!units[i].IsAlive) continue;
                AppendUnitCoordReport(sb, units[i].UnitId, units[i].Coord, hexWidth, ref maxRatio);
            }
        }

        private void AppendUnitCoordReport(System.Text.StringBuilder sb, string unitId, HexCoord coord, float hexWidth, ref float maxRatio)
        {
            Vector3 tileTop = GetHexWorldPos(coord);
            Vector3 feet = TryGetUnitWorldAnchors(unitId, out Vector3 f, out _) ? f : tileTop;
            bool isFlying = !string.IsNullOrEmpty(unitId) && unitId.StartsWith("ENM_WISP", StringComparison.Ordinal);
#if UNITY_EDITOR
            if (_unitTransformById.TryGetValue(unitId, out Transform ut) && ut != null)
                feet = ComputeActualFeetWorldPos(ut);
            if (_hexIndexByCoord.TryGetValue(coord, out int hIdx) && hexSlots[hIdx].topRenderer != null)
            {
                Vector3 bc = hexSlots[hIdx].topRenderer.bounds.center;
                tileTop = new Vector3(bc.x, tileTop.y, bc.z);
            }
#endif
            float dx = feet.x - tileTop.x;
            float dz = feet.z - tileTop.z;
            float distXz = Mathf.Sqrt(dx * dx + dz * dz);
            float pct = (distXz / Mathf.Max(0.1f, hexWidth)) * 100f;
            if (pct > maxRatio) maxRatio = pct;
            string tag = isFlying ? "Flying" : "Grounded";
            sb.AppendLine($"{unitId} ({tag}) | ({coord.X},{coord.Y}) | ({tileTop.x:F3},{tileTop.y:F3},{tileTop.z:F3}) | ({feet.x:F3},{feet.y:F3},{feet.z:F3}) | {distXz:F4} | {pct:F2}%");
        }

        public void SetDebugAlignmentMarkers(
            bool visible,
            BattleStateSnapshot snapshot = null,
            IReadOnlyList<DeploymentSlot> deploySlots = null)
        {
            SetEncounterDebugAlignmentMarkers(visible, snapshot, deploySlots, null);
        }

        public void SetEncounterDebugAlignmentMarkers(
            bool visible,
            BattleStateSnapshot snapshot,
            IReadOnlyList<DeploymentSlot> deploySlots,
            IReadOnlyList<EnemyDeploymentSlot> enemySlots)
        {
            if (_debugMarkersRoot != null)
            {
                if (Application.isPlaying) Destroy(_debugMarkersRoot.gameObject);
                else DestroyImmediate(_debugMarkersRoot.gameObject);
                _debugMarkersRoot = null;
            }
            if (!visible || battleRoot == null) return;

            var root = new GameObject("DebugAlignmentMarkers");
            root.transform.SetParent(battleRoot, false);
            _debugMarkersRoot = root.transform;

            if (snapshot != null)
            {
                for (int i = 0; i < snapshot.Allies.Count; i++)
                    if (snapshot.Allies[i].IsAlive) SpawnUnitMarker(_debugMarkersRoot, snapshot.Allies[i].UnitId, snapshot.Allies[i].Coord);
                for (int i = 0; i < snapshot.Enemies.Count; i++)
                    if (snapshot.Enemies[i].IsAlive) SpawnUnitMarker(_debugMarkersRoot, snapshot.Enemies[i].UnitId, snapshot.Enemies[i].Coord);
            }
            else if (deploySlots != null)
            {
                for (int i = 0; i < deploySlots.Count; i++)
                    SpawnUnitMarker(_debugMarkersRoot, deploySlots[i].HeroId, deploySlots[i].Coord);
                IReadOnlyList<EnemyDeploymentSlot> resolvedEnemies = enemySlots ?? EnemyCatalog.CreateQuickMatchSlots();
                for (int i = 0; i < resolvedEnemies.Count; i++)
                    SpawnUnitMarker(_debugMarkersRoot, resolvedEnemies[i].EnemyId, resolvedEnemies[i].Coord);
            }
        }

        private void SpawnUnitMarker(Transform root, string unitId, HexCoord coord)
        {
            Vector3 tileTop = GetHexWorldPos(coord);
            Vector3 feet = TryGetUnitWorldAnchors(unitId, out Vector3 f, out _) ? f : tileTop;

            // Green flat ring on actual hex top-face center
            CreateMarkerDisc(root, $"TileCenter_{unitId}", tileTop + new Vector3(0f, 0.02f, 0f), new Vector3(0.42f, 0.02f, 0.42f), new Color(0.15f, 1f, 0.35f));
            // Magenta sphere on actual measured feet midpoint
            CreateMarkerDisc(root, $"FeetCenter_{unitId}", feet + new Vector3(0f, 0.06f, 0f), new Vector3(0.22f, 0.12f, 0.22f), new Color(1f, 0.12f, 0.85f));
        }

        private void CreateMarkerDisc(Transform parent, string name, Vector3 worldPos, Vector3 scale, Color col)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localScale = scale;
            DestroyCollider(go);
            go.GetComponent<Renderer>().sharedMaterial = MakeMaterial(col, true);
        }

        public bool TryGetCoordAtRay(Ray ray, out HexCoord coord, out string hitUnitId)
        {
            return TryGetBoardRayHit(ray, out coord, out hitUnitId, out _);
        }

        public bool TryGetBoardRayHit(Ray ray, out HexCoord coord, out string hitUnitId, out bool hitTower)
        {
            BuildLookupTablesIfEmpty();
            coord = default;
            hitUnitId = null;
            hitTower = false;

            RaycastHit[] hits = Physics.RaycastAll(ray, 80f);
            if (hits == null || hits.Length == 0) return false;

            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            for (int i = 0; i < hits.Length; i++)
            {
                if (towerCollider != null && hits[i].collider == towerCollider)
                {
                    hitTower = true;
                    return true;
                }
            }

            // Check if a unit collider was hit directly first
            for (int i = 0; i < hits.Length; i++)
            {
                if (_unitIdByCollider.TryGetValue(hits[i].collider, out string uid))
                {
                    hitUnitId = uid;
                    break;
                }
            }

            // Find the hex under ray (or matching the unit's current local hex position)
            for (int i = 0; i < hits.Length; i++)
            {
                if (_coordByCollider.TryGetValue(hits[i].collider, out HexCoord hc))
                {
                    coord = hc;
                    return true;
                }
            }

            // If we hit a unit collider slightly above its hex, resolve closest hex by X/Z distance
            if (!string.IsNullOrEmpty(hitUnitId) && _unitTransformById.TryGetValue(hitUnitId, out Transform ut) && ut != null)
            {
                float bestDist = float.MaxValue;
                bool found = false;
                Vector3 uPos = ut.localPosition;
                for (int i = 0; i < hexSlots.Length; i++)
                {
                    if (hexSlots[i].tileTransform == null) continue;
                    var hc = new HexCoord(hexSlots[i].x, hexSlots[i].y);
                    Vector3 hPos = hexSlots[i].tileTransform.localPosition;
                    float d = (hPos.x - uPos.x) * (hPos.x - uPos.x) + (hPos.z - uPos.z) * (hPos.z - uPos.z);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        coord = hc;
                        found = true;
                    }
                }
                if (found) return true;
            }

            return false;
        }

        public void SetDeployPreview(IReadOnlyList<DeploymentSlot> slots, IReadOnlyList<EnemyDeploymentSlot> enemySlots = null)
        {
            BuildLookupTablesIfEmpty();
            if (slots == null) return;

            var activeIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < slots.Count; i++)
                activeIds.Add(slots[i].HeroId);

            if (allyUnitSlots != null)
            {
                for (int i = 0; i < allyUnitSlots.Length; i++)
                {
                    if (allyUnitSlots[i].rootTransform == null) continue;
                    bool show = activeIds.Contains(allyUnitSlots[i].unitId);
                    allyUnitSlots[i].rootTransform.gameObject.SetActive(show);
                }
            }

            IReadOnlyList<EnemyDeploymentSlot> resolvedEnemies = enemySlots ?? EnemyCatalog.CreateQuickMatchSlots();
            var activeEnemyIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < resolvedEnemies.Count; i++)
            {
                if (!string.IsNullOrEmpty(resolvedEnemies[i].EnemyId))
                    activeEnemyIds.Add(resolvedEnemies[i].EnemyId);
            }

            if (enemyUnitSlots != null)
            {
                for (int i = 0; i < enemyUnitSlots.Length; i++)
                {
                    if (enemyUnitSlots[i].rootTransform == null) continue;
                    bool show = activeEnemyIds.Contains(enemyUnitSlots[i].unitId);
                    enemyUnitSlots[i].rootTransform.gameObject.SetActive(show);
                }
            }

            foreach (var kv in _dynamicUnitSlots)
                if (kv.Value.rootTransform != null) kv.Value.rootTransform.gameObject.SetActive(false);

            for (int i = 0; i < slots.Count; i++)
            {
                DeploymentSlot slot = slots[i];
                if (_unitTransformById.TryGetValue(slot.HeroId, out Transform t) && t != null)
                {
                    t.gameObject.SetActive(true);
                    PlaceUnitAtHex(t, slot.Coord);
                }
            }

            for (int i = 0; i < resolvedEnemies.Count; i++)
            {
                EnemyDeploymentSlot enemySlot = resolvedEnemies[i];
                Transform t = EnsureEnemyUnitTransformById(enemySlot.EnemyId);
                if (t != null)
                {
                    t.gameObject.SetActive(true);
                    PlaceUnitAtHex(t, enemySlot.Coord);
                }
            }

            // Reset cell markers to clean pre-battle state
            if (cellMarkers != null)
            {
                for (int i = 0; i < cellMarkers.Length; i++)
                    SetCellMarkersState(i, false, false, false, false, false);
            }
        }

        public void SyncBattleState(BattleStateSnapshot snapshot)
        {
            BuildLookupTablesIfEmpty();
            if (snapshot == null) return;

            var activeAllyIds = new HashSet<string>(StringComparer.Ordinal);
            if (snapshot.Allies != null)
            {
                for (int i = 0; i < snapshot.Allies.Count; i++)
                {
                    BattleUnitSnapshot u = snapshot.Allies[i];
                    if (!u.IsAlive) continue;
                    activeAllyIds.Add(u.UnitId);

                    Transform t = EnsureBattleUnitTransform(u);
                    if (t != null)
                    {
                        t.gameObject.SetActive(true);
                        PlaceUnitAtHex(t, u.Coord);
                    }
                }
            }

            if (allyUnitSlots != null)
            {
                for (int i = 0; i < allyUnitSlots.Length; i++)
                {
                    if (allyUnitSlots[i].rootTransform != null && !activeAllyIds.Contains(allyUnitSlots[i].unitId))
                        allyUnitSlots[i].rootTransform.gameObject.SetActive(false);
                }
            }

            var activeEnemyIds = new HashSet<string>(StringComparer.Ordinal);
            if (snapshot.Enemies != null)
            {
                for (int i = 0; i < snapshot.Enemies.Count; i++)
                {
                    BattleUnitSnapshot u = snapshot.Enemies[i];
                    if (!u.IsAlive) continue;
                    activeEnemyIds.Add(u.UnitId);

                    Transform t = EnsureEnemyUnitTransform(u);
                    if (t != null)
                    {
                        t.gameObject.SetActive(true);
                        PlaceUnitAtHex(t, u.Coord);
                    }
                }
            }

            if (enemyUnitSlots != null)
            {
                for (int i = 0; i < enemyUnitSlots.Length; i++)
                {
                    if (enemyUnitSlots[i].rootTransform != null && !activeEnemyIds.Contains(enemyUnitSlots[i].unitId))
                        enemyUnitSlots[i].rootTransform.gameObject.SetActive(false);
                }
            }

            foreach (var kv in _dynamicUnitSlots)
            {
                if (kv.Value.rootTransform != null && !activeAllyIds.Contains(kv.Key) && !activeEnemyIds.Contains(kv.Key))
                    kv.Value.rootTransform.gameObject.SetActive(false);
            }

            // Update cell terrain/lock colors and 3D status/terrain markers
            if (snapshot.Cells != null)
            {
                for (int i = 0; i < snapshot.Cells.Count; i++)
                {
                    BattleCellSnapshot cell = snapshot.Cells[i];
                    if (!_hexIndexByCoord.TryGetValue(cell.Coord, out int idx)) continue;
                    Color topColor = ResolveCellTopColor(cell, hexSlots[idx].defaultTopColor);
                    Color rimColor = ResolveCellRimColor(cell, hexSlots[idx].defaultRimColor);
                    ApplyRendererColor(hexSlots[idx].topRenderer, hexSlots[idx].topMatIndex, topColor, false);
                    ApplyRendererColor(hexSlots[idx].rimRenderer, hexSlots[idx].rimMatIndex, rimColor, true);
                    SetCellMarkersState(
                        idx,
                        cell.Level >= 2 && !cell.IsLocked,
                        cell.IsLocked,
                        cell.HasTrap,
                        cell.HasSpirit,
                        cell.HasStructure);
                }
            }
        }

        private struct EnemyVisualSpec
        {
            public string fbxPath;
            public float scale;
            public Color bodyColor;
            public Color eyeColor;
            public int fallbackType;
            public Color? fbxTint;
            public Color? fbxEmission;
        }

        private static EnemyVisualSpec ResolveEnemyVisualSpec(string unitId, string definitionId, bool isBoss)
        {
            string key = !string.IsNullOrEmpty(definitionId) ? definitionId : (unitId ?? string.Empty);

            if (key.StartsWith("ENM_ELITE_HEXER", StringComparison.OrdinalIgnoreCase) ||
                key.IndexOf("HEXER", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return new EnemyVisualSpec
                {
                    fbxPath = "Assets/Art/Models/SM_Enemy_Knight.fbx",
                    scale = 1.28f,
                    bodyColor = new Color(0.18f, 0.72f, 0.52f),
                    eyeColor = new Color(0.78f, 0.32f, 0.98f),
                    fallbackType = 1,
                    fbxTint = new Color(0.24f, 0.88f, 0.62f),
                    fbxEmission = new Color(0.58f, 0.22f, 0.88f)
                };
            }

            if (key.StartsWith("ENM_BOSS_OVERLORD", StringComparison.OrdinalIgnoreCase) ||
                key.IndexOf("OVERLORD", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return new EnemyVisualSpec
                {
                    fbxPath = "Assets/Art/Models/SM_Enemy_Knight.fbx",
                    scale = 1.44f,
                    bodyColor = new Color(0.82f, 0.16f, 0.22f),
                    eyeColor = new Color(1.0f, 0.82f, 0.24f),
                    fallbackType = 1,
                    fbxTint = new Color(0.92f, 0.20f, 0.24f),
                    fbxEmission = new Color(1.0f, 0.78f, 0.22f)
                };
            }

            if (key.StartsWith("ENM_WISP", StringComparison.OrdinalIgnoreCase) ||
                key.IndexOf("WISP", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return new EnemyVisualSpec
                {
                    fbxPath = "Assets/Art/Models/SM_Enemy_Wisp.fbx",
                    scale = 1.18f,
                    bodyColor = new Color(0.66f, 0.34f, 0.94f),
                    eyeColor = new Color(0.94f, 0.76f, 1.0f),
                    fallbackType = 2
                };
            }

            if (key.StartsWith("ENM_KNIGHT", StringComparison.OrdinalIgnoreCase) ||
                key.IndexOf("KNIGHT", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return new EnemyVisualSpec
                {
                    fbxPath = "Assets/Art/Models/SM_Enemy_Knight.fbx",
                    scale = 1.18f,
                    bodyColor = new Color(0.46f, 0.32f, 0.68f),
                    eyeColor = new Color(1.0f, 0.34f, 0.42f),
                    fallbackType = 1
                };
            }

            if (isBoss)
            {
                return new EnemyVisualSpec
                {
                    fbxPath = "Assets/Art/Models/SM_Enemy_Knight.fbx",
                    scale = 1.44f,
                    bodyColor = new Color(0.82f, 0.16f, 0.22f),
                    eyeColor = new Color(1.0f, 0.82f, 0.24f),
                    fallbackType = 1,
                    fbxTint = new Color(0.92f, 0.20f, 0.24f),
                    fbxEmission = new Color(1.0f, 0.78f, 0.22f)
                };
            }

            return new EnemyVisualSpec
            {
                fbxPath = "Assets/Art/Models/SM_Enemy_Golem.fbx",
                scale = 1.18f,
                bodyColor = new Color(0.72f, 0.42f, 0.26f),
                eyeColor = new Color(1.0f, 0.68f, 0.24f),
                fallbackType = 0
            };
        }

        private Transform EnsureEnemyUnitTransform(BattleUnitSnapshot u)
        {
            if (u == null || string.IsNullOrEmpty(u.UnitId)) return null;
            return EnsureEnemyUnitTransformById(u.UnitId, u.DefinitionId, u.IsBoss);
        }

        private Transform EnsureEnemyUnitTransformById(string unitId, string definitionId = null, bool isBoss = false)
        {
            if (string.IsNullOrEmpty(unitId)) return null;
            if (_unitTransformById.TryGetValue(unitId, out Transform existing) && existing != null)
                return existing;
            if (battleRoot == null) return null;

            EnemyVisualSpec spec = ResolveEnemyVisualSpec(unitId, definitionId, isBoss);
            GameObject go = BuildMonsterSilhouette(
                $"Enemy_Dynamic_{unitId}",
                battleRoot,
                Vector3.zero,
                spec.bodyColor,
                spec.eyeColor,
                spec.fallbackType);

            float silhouetteScale = spec.scale / 1.18f;
            if (Mathf.Abs(silhouetteScale - 1f) > 0.01f)
                go.transform.localScale = Vector3.one * silhouetteScale;

            AttachUnitCollider(go);
            ComputeUnitAnchorOffsets(go.transform, out Vector3 fOff, out Vector3 hOff);

            Collider col = go.GetComponent<Collider>();
            if (col == null) col = go.GetComponentInChildren<Collider>(true);
            if (col != null) _unitIdByCollider[col] = unitId;

            var slot = new UnitRigSlot
            {
                unitId = unitId,
                rootTransform = go.transform,
                feetLocalOffset = fOff,
                headLocalOffset = hOff
            };
            _dynamicUnitSlots[unitId] = slot;
            _unitTransformById[unitId] = go.transform;
            return go.transform;
        }

        private Transform EnsureBattleUnitTransform(BattleUnitSnapshot u)
        {
            if (u == null || string.IsNullOrEmpty(u.UnitId)) return null;
            if (_unitTransformById.TryGetValue(u.UnitId, out Transform existing) && existing != null)
                return existing;

            if (u.IsSubUnit && subUnitSlot.rootTransform != null && battleRoot != null)
            {
                GameObject clone = Instantiate(subUnitSlot.rootTransform.gameObject, battleRoot, false);
                clone.name = $"SubUnit_{u.UnitId}";
                clone.SetActive(true);
                Collider col = clone.GetComponent<Collider>();
                if (col == null) col = clone.GetComponentInChildren<Collider>(true);
                if (col != null) _unitIdByCollider[col] = u.UnitId;
                var slot = new UnitRigSlot
                {
                    unitId = u.UnitId,
                    rootTransform = clone.transform,
                    feetLocalOffset = subUnitSlot.feetLocalOffset,
                    headLocalOffset = subUnitSlot.headLocalOffset
                };
                _dynamicUnitSlots[u.UnitId] = slot;
                _unitTransformById[u.UnitId] = clone.transform;
                return clone.transform;
            }
            return null;
        }

        private void SetCellMarkersState(int idx, bool lv2, bool locked, bool trap, bool spirit, bool structure)
        {
            if (cellMarkers == null || idx < 0 || idx >= cellMarkers.Length) return;
            var m = cellMarkers[idx];
            if (m.lv2Marker != null) m.lv2Marker.SetActive(lv2);
            if (m.lockMarker != null) m.lockMarker.SetActive(locked);
            if (m.trapMarker != null) m.trapMarker.SetActive(trap);
            if (m.spiritMarker != null) m.spiritMarker.SetActive(spirit);
            if (m.structureMarker != null) m.structureMarker.SetActive(structure);
        }

        public void PlayTowerTriggerPulse(IReadOnlyList<HexCoord> affectedCoords = null)
        {
            if (towerAnchor != null)
            {
                towerAnchor.DOKill(true);
                towerAnchor.DOPunchScale(Vector3.one * 0.22f, 0.45f, 6, 0.5f).SetUpdate(true).SetLink(gameObject);
            }
            if (affectedCoords != null)
            {
                for (int i = 0; i < affectedCoords.Count; i++)
                {
                    if (_hexIndexByCoord.TryGetValue(affectedCoords[i], out int idx) && hexSlots[idx].tileTransform != null)
                    {
                        Transform tt = hexSlots[idx].tileTransform;
                        tt.DOKill(true);
                        tt.DOPunchPosition(Vector3.up * 0.16f, 0.35f, 4, 0.4f).SetUpdate(true).SetLink(gameObject);
                    }
                }
            }
        }

        public void SetHexHighlights(
            HashSet<HexCoord> validCoords,
            HexCoord? hoveredCoord,
            bool hoveredValid,
            HexCoord? selectedDeployCoord,
            BattleStateSnapshot snapshot = null)
        {
            BuildLookupTablesIfEmpty();
            Dictionary<HexCoord, BattleCellSnapshot> cellMap = null;
            if (snapshot != null && snapshot.Cells != null)
            {
                cellMap = new Dictionary<HexCoord, BattleCellSnapshot>(snapshot.Cells.Count);
                for (int i = 0; i < snapshot.Cells.Count; i++)
                    cellMap[snapshot.Cells[i].Coord] = snapshot.Cells[i];
            }

            for (int i = 0; i < hexSlots.Length; i++)
            {
                var slot = hexSlots[i];
                if (slot.tileTransform == null) continue;
                var hc = new HexCoord(slot.x, slot.y);

                Color topCol = slot.defaultTopColor;
                Color rimCol = slot.defaultRimColor;
                if (cellMap != null && cellMap.TryGetValue(hc, out BattleCellSnapshot cell))
                {
                    topCol = ResolveCellTopColor(cell, slot.defaultTopColor);
                    rimCol = ResolveCellRimColor(cell, slot.defaultRimColor);
                }

                if (selectedDeployCoord.HasValue && selectedDeployCoord.Value.Equals(hc))
                {
                    rimCol = new Color(1.0f, 0.85f, 0.25f);
                    topCol = Color.Lerp(topCol, new Color(1.0f, 0.90f, 0.40f), 0.35f);
                }
                else if (hoveredCoord.HasValue && hoveredCoord.Value.Equals(hc))
                {
                    rimCol = hoveredValid ? new Color(0.28f, 1.0f, 0.62f) : new Color(1.0f, 0.26f, 0.32f);
                    topCol = Color.Lerp(topCol, rimCol, 0.42f);
                }
                else if (validCoords != null && validCoords.Contains(hc))
                {
                    rimCol = new Color(0.32f, 0.96f, 1.0f);
                    topCol = Color.Lerp(topCol, new Color(0.32f, 0.96f, 1.0f), 0.22f);
                }

                ApplyRendererColor(slot.topRenderer, slot.topMatIndex, topCol, false);
                ApplyRendererColor(slot.rimRenderer, slot.rimMatIndex, rimCol, true);
            }
        }

        private void PlaceUnitAtHex(Transform t, HexCoord coord)
        {
            Vector3 hexTopLocal = GetHexTopLocalPos(coord);
            t.DOKill(false);
            t.localPosition = new Vector3(hexTopLocal.x, hexTopLocal.y + 0.01f, hexTopLocal.z);
            StartUnitIdleBob(t, hexTopLocal.y + 0.01f);
        }

        private void StartUnitIdleBob(Transform t, float baseY)
        {
            if (!Application.isPlaying || t == null) return;
            t.DOLocalMoveY(baseY + 0.04f, 1.7f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        }

        private static Color ResolveCellTopColor(BattleCellSnapshot cell, Color fallback)
        {
            if (cell.IsLocked) return new Color(0.24f, 0.25f, 0.32f);
            switch (cell.Element)
            {
                case ElementType.Earth: return cell.Level >= 2 ? new Color(0.92f, 0.72f, 0.30f) : new Color(0.76f, 0.58f, 0.26f);
                case ElementType.Fire:  return cell.Level >= 2 ? new Color(0.96f, 0.42f, 0.22f) : new Color(0.80f, 0.34f, 0.22f);
                case ElementType.Water: return cell.Level >= 2 ? new Color(0.26f, 0.76f, 1.00f) : new Color(0.24f, 0.58f, 0.86f);
                case ElementType.Wind:  return cell.Level >= 2 ? new Color(0.26f, 0.90f, 0.68f) : new Color(0.24f, 0.72f, 0.54f);
                default:                return fallback;
            }
        }

        private static Color ResolveCellRimColor(BattleCellSnapshot cell, Color fallback)
        {
            if (cell.IsLocked) return new Color(0.68f, 0.32f, 0.78f);
            if (cell.HasTrap) return new Color(1.00f, 0.44f, 0.16f);
            if (cell.HasStructure) return new Color(1.00f, 0.84f, 0.32f);
            if (cell.HasSpirit) return new Color(0.32f, 0.96f, 1.00f);
            if (cell.Element != ElementType.None)
            {
                switch (cell.Element)
                {
                    case ElementType.Earth: return new Color(0.95f, 0.76f, 0.32f);
                    case ElementType.Fire:  return new Color(1.00f, 0.48f, 0.24f);
                    case ElementType.Water: return new Color(0.32f, 0.86f, 1.00f);
                    case ElementType.Wind:  return new Color(0.30f, 0.94f, 0.72f);
                }
            }
            return fallback;
        }

        private void ApplyRendererColor(MeshRenderer r, int matIndex, Color col, bool emissive)
        {
            if (r == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb, matIndex);
            _mpb.SetColor("_BaseColor", col);
            _mpb.SetColor("_Color", col);
            _mpb.SetColor("_EmissionColor", emissive ? col * 0.52f : Color.black);
            r.SetPropertyBlock(_mpb, matIndex);
        }

        private void BuildLookupTablesIfEmpty()
        {
            if (_hexIndexByCoord.Count == 0) BuildLookupTables();
        }

        private void ApplyCamera(Vector3 pos, Vector3 lookAt, float fov, Color bg)
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null) return;
            cam.DOKill();
            cam.transform.DOKill();
            cam.fieldOfView = fov;
            cam.backgroundColor = bg;
            cam.clearFlags = CameraClearFlags.SolidColor;

            Vector3 dir = lookAt - pos;
            Quaternion targetRot = dir.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(dir.normalized, Vector3.up)
                : cam.transform.rotation;

            if (Application.isPlaying)
            {
                cam.transform.DOMove(pos, 0.45f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
                cam.transform.DORotateQuaternion(targetRot, 0.45f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
            }
            else
            {
                cam.transform.position = pos;
                cam.transform.rotation = targetRot;
            }
        }

        private void StartIdleBobs()
        {
            if (!Application.isPlaying) return;

            for (int i = 0; i < lobbyHeroTransforms.Length; i++)
            {
                Transform t = lobbyHeroTransforms[i];
                if (t == null) continue;
                t.DOKill();
                Vector3 p = t.localPosition;
                p.y = 0.02f;
                t.localPosition = p;
                t.DOLocalMoveY(0.10f, 1.8f + i * 0.25f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
            }

            for (int i = 0; i < battleAllyTransforms.Length; i++)
            {
                Transform t = battleAllyTransforms[i];
                if (t == null) continue;
                t.DOKill();
                Vector3 p = t.localPosition;
                p.y = 0.02f;
                t.localPosition = p;
                t.DOLocalMoveY(0.08f, 1.6f + i * 0.2f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
            }

            for (int i = 0; i < battleEnemyTransforms.Length; i++)
            {
                Transform t = battleEnemyTransforms[i];
                if (t == null) continue;
                t.DOKill();
                Vector3 p = t.localPosition;
                p.y = 0.02f;
                t.localPosition = p;
                t.DOLocalMoveY(0.08f, 1.7f + i * 0.22f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
            }

            if (enemyUnitSlots != null)
            {
                for (int i = battleEnemyTransforms.Length; i < enemyUnitSlots.Length; i++)
                {
                    Transform t = enemyUnitSlots[i].rootTransform;
                    if (t == null) continue;
                    t.DOKill();
                    Vector3 p = t.localPosition;
                    p.y = 0.02f;
                    t.localPosition = p;
                    t.DOLocalMoveY(0.08f, 1.7f + (i % 3) * 0.22f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
                }
            }

            if (towerAnchor != null)
            {
                Transform gem = towerAnchor.Find("TowerCrystal");
                if (gem != null)
                {
                    gem.DOKill();
                    gem.DOLocalRotate(new Vector3(0f, 360f, 0f), 6f, RotateMode.FastBeyond360)
                        .SetEase(Ease.Linear).SetLoops(-1).SetLink(gameObject);
                }
            }
        }

        public void PlayUnitActionPulse(string unitId)
        {
            BuildLookupTablesIfEmpty();
            if (string.IsNullOrEmpty(unitId)) return;
            if (_unitTransformById.TryGetValue(unitId, out Transform t) && t != null)
            {
                t.DOKill(true);
                t.DOPunchScale(Vector3.one * 0.16f, 0.24f, 6, 0.6f).SetUpdate(true).SetLink(gameObject);
            }
        }

        public void PlayUnitHitShake(string unitId)
        {
            BuildLookupTablesIfEmpty();
            if (string.IsNullOrEmpty(unitId)) return;
            if (_unitTransformById.TryGetValue(unitId, out Transform t) && t != null)
            {
                t.DOKill(true);
                t.DOShakePosition(0.24f, new Vector3(0.20f, 0.04f, 0.15f), 14, 90f, false, true).SetUpdate(true).SetLink(gameObject);
            }
        }

        public void PlayAllyActionPulse(int idx)
        {
            if (battleAllyTransforms == null || idx < 0 || idx >= battleAllyTransforms.Length) return;
            Transform t = battleAllyTransforms[idx];
            if (t == null) return;
            t.DOKill(true);
            t.DOPunchScale(Vector3.one * 0.18f, 0.25f, 6, 0.6f).SetUpdate(true).SetLink(gameObject);
            t.DOPunchPosition(Vector3.forward * 0.35f, 0.25f, 5, 0.5f).SetUpdate(true).SetLink(gameObject);
        }

        public void PlayEnemyHitShake(int idx)
        {
            Transform t = null;
            if (battleEnemyTransforms != null && idx >= 0 && idx < battleEnemyTransforms.Length)
                t = battleEnemyTransforms[idx];
            else if (enemyUnitSlots != null && idx >= 0 && idx < enemyUnitSlots.Length)
                t = enemyUnitSlots[idx].rootTransform;
            if (t == null) return;
            t.DOKill(true);
            t.DOShakePosition(0.25f, new Vector3(0.22f, 0.05f, 0.16f), 14, 90f, false, true).SetUpdate(true).SetLink(gameObject);
        }

        public void SetEnemyAlive(int idx, bool alive)
        {
            Transform t = null;
            if (battleEnemyTransforms != null && idx >= 0 && idx < battleEnemyTransforms.Length)
                t = battleEnemyTransforms[idx];
            else if (enemyUnitSlots != null && idx >= 0 && idx < enemyUnitSlots.Length)
                t = enemyUnitSlots[idx].rootTransform;
            if (t != null) t.gameObject.SetActive(alive);
        }

        private void BuildLobbyDiorama(Transform parent)
        {
#if UNITY_EDITOR
            GameObject islandPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_LobbyIsland_Diorama.fbx");
            if (islandPrefab != null)
            {
                GameObject isl = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(islandPrefab, parent);
                isl.name = "SM_LobbyIsland_Diorama";
                isl.transform.localPosition = new Vector3(0f, 0f, 0.35f);
                isl.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
                isl.transform.localScale = Vector3.one * 1.12f;
                EnsureUrpMaterials(isl);
            }
            else
#endif
            {
                CreateCylinder("IslandTopHex", parent, new Vector3(0f, -0.05f, 0.6f), new Vector3(6.8f, 0.28f, 5.8f), new Color(0.28f, 0.66f, 0.42f), 6);
                CreateCylinder("IslandRim", parent, new Vector3(0f, -0.18f, 0.6f), new Vector3(7.1f, 0.20f, 6.1f), new Color(0.91f, 0.77f, 0.41f), 6);
            }

            lobbyHeroTransforms = new Transform[3];
            lobbyHeroTransforms[0] = SpawnUnitModel("Heroine_Aurelia_Shield", "Assets/Art/Models/SM_Hero_Knight.fbx", parent,
                new Vector3(-1.35f, 0.0f, -0.35f), 1.38f, 180f, new Color(0.92f, 0.76f, 0.34f), new Color(0.95f, 0.85f, 0.72f), 0).transform;
            lobbyHeroTransforms[1] = SpawnUnitModel("Heroine_Ignis_Staff", "Assets/Art/Models/SM_Hero_FlameMage.fbx", parent,
                new Vector3(0f, 0.0f, -0.95f), 1.42f, 180f, new Color(0.95f, 0.38f, 0.24f), new Color(0.96f, 0.86f, 0.76f), 2).transform;
            lobbyHeroTransforms[2] = SpawnUnitModel("Heroine_Sylpha_Blades", "Assets/Art/Models/SM_Hero_BladeDancer.fbx", parent,
                new Vector3(1.35f, 0.0f, -0.35f), 1.38f, 180f, new Color(0.25f, 0.84f, 0.64f), new Color(0.95f, 0.86f, 0.78f), 1).transform;
        }

        private void BuildBattleArena20Hex(Transform parent)
        {
            Color enemyRim = new Color(0.92f, 0.28f, 0.34f);
            Color enemyStone = new Color(0.28f, 0.26f, 0.35f);
            Color allyRim = new Color(0.30f, 0.88f, 1.0f);
            Color allyStone = new Color(0.26f, 0.33f, 0.44f);
            Color towerRim = new Color(0.95f, 0.78f, 0.34f);
            Color towerStone = new Color(0.20f, 0.26f, 0.38f);

            var slots = new List<HexTileSlot>(20);
            HexCoord[] enemyCoords =
            {
                new HexCoord(1, -1), new HexCoord(1, 0),
                new HexCoord(2, -1), new HexCoord(2, 0), new HexCoord(2, 1),
                new HexCoord(3, -1), new HexCoord(3, 0),
                new HexCoord(4, -1), new HexCoord(4, 0), new HexCoord(4, 1)
            };
            for (int i = 0; i < enemyCoords.Length; i++)
            {
                HexCoord c = enemyCoords[i];
                Vector3 pos = HexCoordToLocalPos(c);
                slots.Add(CreateHexTile($"EnemyHex_{c.X}_{c.Y}", parent, c, pos, enemyStone, enemyRim));
            }

            HexCoord[] allyCoords =
            {
                new HexCoord(-1, -1), new HexCoord(-1, 0), new HexCoord(-1, 1),
                new HexCoord(-2, -1), new HexCoord(-2, 0),
                new HexCoord(-3, -1), new HexCoord(-3, 0), new HexCoord(-3, 1),
                new HexCoord(-4, -1), new HexCoord(-4, 0)
            };
            for (int i = 0; i < allyCoords.Length; i++)
            {
                HexCoord c = allyCoords[i];
                Vector3 pos = HexCoordToLocalPos(c);
                slots.Add(CreateHexTile($"AllyHex_{c.X}_{c.Y}", parent, c, pos, allyStone, allyRim));
            }

            hexSlots = slots.ToArray();
            cellMarkers = new CellMarkerSlot[hexSlots.Length];
            for (int i = 0; i < hexSlots.Length; i++)
            {
                if (hexSlots[i].tileTransform != null)
                    cellMarkers[i] = BuildCellMarkers(hexSlots[i].tileTransform);
            }

            // Dedicated non-playable hex tile for ENV_TOWER at left-center (-1.5 * HexColStep, 0, +0.5 * HexRowStep),
            // adjacent to (-1,-1), (1,-1), and (2,-1).
            HexTileSlot towerHex = CreateHexTile("TowerHex_LeftMid", parent, new HexCoord(0, -2), TowerHexLocalPos, towerStone, towerRim, attachCollider: false);
            Vector3 towerBaseLocal = TowerHexLocalPos;
            if (towerHex.tileTransform != null)
            {
                Vector3 worldTop = towerHex.tileTransform.TransformPoint(towerHex.topCenterLocalOffset);
                towerBaseLocal = parent.InverseTransformPoint(worldTop);
            }

            // ENV_TOWER spire seated on its dedicated left-center hex
            GameObject tower = new GameObject("ENV_TOWER");
            tower.transform.SetParent(parent, false);
            tower.transform.localPosition = towerBaseLocal;
#if UNITY_EDITOR
            GameObject towerPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_EnvTower_Spire.fbx");
            if (towerPrefab != null)
            {
                GameObject tw = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(towerPrefab, tower.transform);
                tw.name = "TowerCrystal";
                tw.transform.localPosition = Vector3.zero;
                tw.transform.localScale = Vector3.one * 0.88f;
                EnsureUrpMaterials(tw);
            }
            else
#endif
            {
                CreateCylinder("TowerBase", tower.transform, new Vector3(0f, 0.4f, 0f), new Vector3(1.3f, 0.4f, 1.3f), new Color(0.26f, 0.34f, 0.50f), 6);
                CreateCrystal("TowerCrystal", tower.transform, new Vector3(0f, 1.45f, 0f), new Vector3(0.45f, 0.85f, 0.45f), new Color(0.30f, 0.88f, 1.0f));
            }
            var tCol = tower.AddComponent<CapsuleCollider>();
            tCol.center = new Vector3(0f, 1.05f, 0f);
            tCol.radius = 0.78f;
            tCol.height = 2.2f;
            towerCollider = tCol;
            towerAnchor = tower.transform;

            // Pre-build all 6 Hero models + SubUnit template centered cleanly on hex coordinates!
            DeploymentSlot[] defAllies = BattleConfig.CreateDefaultAllySlots();
            EnemyDeploymentSlot[] defEnemies = EnemyCatalog.CreateQuickMatchSlots();

            string[] allHeroIds = {
                HeroCatalog.Aurelia.Id, HeroCatalog.Kaira.Id, HeroCatalog.Ignis.Id,
                HeroCatalog.Nereia.Id, HeroCatalog.Sylpha.Id, HeroCatalog.Vespera.Id
            };
            string[] allyPaths = {
                "Assets/Art/Models/SM_Hero_Knight.fbx",
                "Assets/Art/Models/SM_Hero_Knight.fbx",
                "Assets/Art/Models/SM_Hero_FlameMage.fbx",
                "Assets/Art/Models/SM_Hero_FlameMage.fbx",
                "Assets/Art/Models/SM_Hero_BladeDancer.fbx",
                "Assets/Art/Models/SM_Hero_BladeDancer.fbx"
            };
            Color[] allyOutfit = {
                new Color(0.92f, 0.76f, 0.34f),
                new Color(0.84f, 0.52f, 0.22f),
                new Color(0.95f, 0.38f, 0.24f),
                new Color(0.24f, 0.68f, 0.96f),
                new Color(0.25f, 0.84f, 0.64f),
                new Color(0.76f, 0.24f, 0.44f)
            };
            int[] allyWeapons = { 0, 0, 2, 2, 1, 1 };

            battleAllyTransforms = new Transform[3];
            allyUnitSlots = new UnitRigSlot[6];
            int mainIdx = 0;
            for (int i = 0; i < 6; i++)
            {
                string hid = allHeroIds[i];
                HexCoord c = new HexCoord(-1, 0);
                bool isDefault = false;
                for (int d = 0; d < defAllies.Length; d++)
                {
                    if (string.Equals(defAllies[d].HeroId, hid, StringComparison.Ordinal))
                    {
                        c = defAllies[d].Coord;
                        isDefault = true;
                        break;
                    }
                }
                Vector3 pos = HexCoordToLocalPos(c) + new Vector3(0f, 0.02f, 0f);
                GameObject go = SpawnUnitModel($"Ally_{i}_{hid}", allyPaths[i], parent, pos, 1.18f, 0f, allyOutfit[i], new Color(0.95f, 0.85f, 0.74f), allyWeapons[i]);
                AttachUnitCollider(go);
                ComputeUnitAnchorOffsets(go.transform, out Vector3 fOff, out Vector3 hOff);
                allyUnitSlots[i] = new UnitRigSlot { unitId = hid, rootTransform = go.transform, feetLocalOffset = fOff, headLocalOffset = hOff };
                go.SetActive(isDefault);
                if (isDefault && mainIdx < 3)
                    battleAllyTransforms[mainIdx++] = go.transform;
            }

            // Pre-build Tide Spirit SubUnit template (hidden until Nereia Sun Skill summons it)
            GameObject subGo = new GameObject("SubUnit_Template_SUB_HERO_04");
            subGo.transform.SetParent(parent, false);
            subGo.transform.localPosition = HexCoordToLocalPos(new HexCoord(-1, -1)) + new Vector3(0f, 0.02f, 0f);
            CreateCylinder("SpiritRing", subGo.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.75f, 0.03f, 0.75f), new Color(0.28f, 0.86f, 1.0f), 12, true);
            CreateSphere("SpiritOrb", subGo.transform, new Vector3(0f, 0.78f, 0f), new Vector3(0.55f, 0.65f, 0.55f), new Color(0.32f, 0.86f, 1.0f), true);
            CreateCrystal("SpiritCrest", subGo.transform, new Vector3(0f, 1.28f, 0f), new Vector3(0.22f, 0.30f, 0.22f), new Color(0.72f, 0.96f, 1.0f));
            AttachUnitCollider(subGo);
            ComputeUnitAnchorOffsets(subGo.transform, out Vector3 sfOff, out Vector3 shOff);
            subUnitSlot = new UnitRigSlot { unitId = "SUB_HERO_04", rootTransform = subGo.transform, feetLocalOffset = sfOff, headLocalOffset = shOff };
            subGo.SetActive(false);

            // Pre-build 3 QuickMatch enemies (active) + Run Elite & Boss enemies (inactive by default)
            battleEnemyTransforms = new Transform[3];
            enemyUnitSlots = new UnitRigSlot[5];
            string[] enemyIds = new string[5];
            HexCoord[] enemyDefaultCoords = new HexCoord[5];
            for (int i = 0; i < 3; i++)
            {
                enemyIds[i] = defEnemies[i].EnemyId;
                enemyDefaultCoords[i] = defEnemies[i].Coord;
            }
            enemyIds[3] = "ENM_ELITE_HEXER";
            enemyDefaultCoords[3] = new HexCoord(2, 0);
            enemyIds[4] = "ENM_BOSS_OVERLORD";
            enemyDefaultCoords[4] = new HexCoord(2, 0);

            for (int i = 0; i < 5; i++)
            {
                string eid = enemyIds[i];
                HexCoord c = enemyDefaultCoords[i];
                Vector3 pos = HexCoordToLocalPos(c) + new Vector3(0f, 0.02f, 0f);
                EnemyVisualSpec spec = ResolveEnemyVisualSpec(eid, eid, i == 4);
                GameObject go = SpawnMonsterModel(
                    $"Enemy_{i}_{eid}",
                    spec.fbxPath,
                    parent,
                    pos,
                    spec.scale,
                    180f,
                    spec.bodyColor,
                    spec.eyeColor,
                    spec.fallbackType,
                    spec.fbxTint,
                    spec.fbxEmission);
                AttachUnitCollider(go);
                if (i < 3) battleEnemyTransforms[i] = go.transform;
                ComputeUnitAnchorOffsets(go.transform, out Vector3 fOff, out Vector3 hOff);
                enemyUnitSlots[i] = new UnitRigSlot { unitId = eid, rootTransform = go.transform, feetLocalOffset = fOff, headLocalOffset = hOff };
                go.SetActive(i < 3);
            }
        }

        private CellMarkerSlot BuildCellMarkers(Transform tileRoot)
        {
            var slot = new CellMarkerSlot();
            // Scale compensates for SM_HexTile_Beveled (1.78, 1.15, 1.32) or fallback (1,1,1)
            Vector3 invScale = new Vector3(
                1f / Mathf.Max(0.1f, tileRoot.localScale.x),
                1f / Mathf.Max(0.1f, tileRoot.localScale.y),
                1f / Mathf.Max(0.1f, tileRoot.localScale.z));

            // Lv2 marker: two crisp golden pips on front-rim so elemental tile face stays visible
            var lv2 = new GameObject("Lv2Marker");
            lv2.transform.SetParent(tileRoot, false);
            lv2.transform.localScale = invScale;
            CreateCrystal("Lv2PipL", lv2.transform, new Vector3(-0.30f, 0.22f, 0.42f), new Vector3(0.20f, 0.16f, 0.20f), new Color(1.0f, 0.90f, 0.35f));
            CreateCrystal("Lv2PipR", lv2.transform, new Vector3(0.30f, 0.22f, 0.42f), new Vector3(0.20f, 0.16f, 0.20f), new Color(1.0f, 0.90f, 0.35f));
            lv2.SetActive(false);
            slot.lv2Marker = lv2;

            // Lock marker: crossed dark-purple barrier bars
            var lck = new GameObject("LockMarker");
            lck.transform.SetParent(tileRoot, false);
            lck.transform.localScale = invScale;
            var barA = CreateBox("BarA", lck.transform, new Vector3(0f, 0.22f, 0f), new Vector3(1.20f, 0.16f, 0.18f), new Color(0.55f, 0.22f, 0.72f), true);
            barA.transform.localEulerAngles = new Vector3(0f, 36f, 0f);
            var barB = CreateBox("BarB", lck.transform, new Vector3(0f, 0.22f, 0f), new Vector3(1.20f, 0.16f, 0.18f), new Color(0.55f, 0.22f, 0.72f), true);
            barB.transform.localEulerAngles = new Vector3(0f, -36f, 0f);
            lck.SetActive(false);
            slot.lockMarker = lck;

            // BombTrap marker: orange/red hazard diamond
            var trp = new GameObject("TrapMarker");
            trp.transform.SetParent(tileRoot, false);
            trp.transform.localScale = invScale;
            CreateCrystal("TrapCore", trp.transform, new Vector3(0f, 0.28f, 0f), new Vector3(0.46f, 0.34f, 0.46f), new Color(1.0f, 0.38f, 0.12f));
            trp.SetActive(false);
            slot.trapMarker = trp;

            // Spirit marker: floating cyan elemental orb
            var spr = new GameObject("SpiritMarker");
            spr.transform.SetParent(tileRoot, false);
            spr.transform.localScale = invScale;
            CreateSphere("SpiritOrb", spr.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.44f, 0.44f, 0.44f), new Color(0.32f, 0.96f, 1.0f), true);
            spr.SetActive(false);
            slot.spiritMarker = spr;

            // Watchtower marker: gold & cyan miniature turret spire
            var stc = new GameObject("WatchtowerMarker");
            stc.transform.SetParent(tileRoot, false);
            stc.transform.localScale = invScale;
            CreateCylinder("TowerPillar", stc.transform, new Vector3(0f, 0.40f, 0f), new Vector3(0.42f, 0.48f, 0.42f), new Color(0.88f, 0.74f, 0.32f), 6);
            CreateCrystal("TowerGem", stc.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.26f, 0.30f, 0.26f), new Color(0.32f, 0.96f, 1.0f));
            stc.SetActive(false);
            slot.structureMarker = stc;

            return slot;
        }

        private static void AttachUnitCollider(GameObject go)
        {
            if (go == null) return;
            var col = go.GetComponent<CapsuleCollider>();
            if (col == null) col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.95f, 0f);
            col.radius = 0.62f;
            col.height = 1.95f;
        }

        private HexTileSlot CreateHexTile(string name, Transform parent, HexCoord coord, Vector3 pos, Color topColor, Color rimColor, bool attachCollider = true)
        {
            HexTileSlot slot = new HexTileSlot
            {
                x = coord.X,
                y = coord.Y,
                defaultTopColor = topColor,
                defaultRimColor = rimColor
            };

#if UNITY_EDITOR
            GameObject hexPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_HexTile_Beveled.fbx");
            if (hexPrefab != null)
            {
                GameObject tile = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(hexPrefab, parent);
                tile.name = name;
                tile.transform.localPosition = pos;
                tile.transform.localScale = new Vector3(1.78f, 1.15f, 1.32f);
                if (attachCollider)
                {
                    BoxCollider box = tile.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, 0.06f, 0f);
                    box.size = new Vector3(1.06f, 0.28f, 0.88f);
                }

                MeshRenderer[] rends = tile.GetComponentsInChildren<MeshRenderer>(true);
                foreach (var r in rends)
                {
                    Material[] mats = r.sharedMaterials;
                    Material[] next = new Material[mats.Length];
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string mName = mats[i] != null ? mats[i].name : "";
                        if (mName.Contains("Mat_Rim"))
                        {
                            next[i] = MakeMaterial(rimColor, true);
                            slot.rimRenderer = r;
                            slot.rimMatIndex = i;
                        }
                        else if (mName.Contains("Mat_Top"))
                        {
                            next[i] = MakeMaterial(topColor, false);
                            slot.topRenderer = r;
                            slot.topMatIndex = i;
                        }
                        else
                        {
                            next[i] = MakeMaterial(new Color(0.28f, 0.30f, 0.36f), false);
                        }
                    }
                    r.sharedMaterials = next;
                }
                slot.tileTransform = tile.transform;
                ComputeHexTopMetrics(tile.transform, slot.topRenderer, out slot.topCenterLocalOffset, out slot.worldWidth);
                return slot;
            }
#endif
            GameObject ftile = new GameObject(name);
            ftile.transform.SetParent(parent, false);
            ftile.transform.localPosition = pos;
            if (attachCollider)
            {
                BoxCollider fb = ftile.AddComponent<BoxCollider>();
                fb.center = new Vector3(0f, 0.06f, 0f);
                fb.size = new Vector3(1.85f, 0.28f, 1.15f);
            }

            GameObject rim = new GameObject("Rim");
            rim.transform.SetParent(ftile.transform, false);
            rim.transform.localScale = new Vector3(1.48f, 0.82f, 1.12f);
            rim.AddComponent<MeshFilter>().sharedMesh = _hexMesh;
            slot.rimRenderer = rim.AddComponent<MeshRenderer>();
            slot.rimRenderer.sharedMaterial = MakeMaterial(rimColor, true);

            GameObject top = new GameObject("Face");
            top.transform.SetParent(ftile.transform, false);
            top.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            top.transform.localScale = new Vector3(1.36f, 0.85f, 1.02f);
            top.AddComponent<MeshFilter>().sharedMesh = _hexMesh;
            slot.topRenderer = top.AddComponent<MeshRenderer>();
            slot.topRenderer.sharedMaterial = MakeMaterial(topColor, false);

            slot.tileTransform = ftile.transform;
            ComputeHexTopMetrics(ftile.transform, slot.topRenderer, out slot.topCenterLocalOffset, out slot.worldWidth);
            return slot;
        }

        private GameObject SpawnUnitModel(string name, string fbxPath, Transform parent, Vector3 pos, float scale, float yaw, Color outfit, Color skin, int weaponFallback)
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (prefab != null)
            {
                GameObject holder = new GameObject(name);
                holder.transform.SetParent(parent, false);
                holder.transform.localPosition = pos;
                holder.transform.localEulerAngles = new Vector3(0f, yaw, 0f);

                GameObject go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, holder.transform);
                go.name = "Model";
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one * scale;
                EnsureUrpMaterials(go);
                CenterChildModelXZ(holder.transform, go.transform);
                return holder;
            }
#endif
            return BuildHeroineSilhouette(name, parent, pos, outfit, skin, weaponFallback, yaw);
        }

        private GameObject SpawnMonsterModel(string name, string fbxPath, Transform parent, Vector3 pos, float scale, float yaw, Color body, Color eye, int typeFallback, Color? fbxTint = null, Color? fbxEmission = null)
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (prefab != null)
            {
                GameObject holder = new GameObject(name);
                holder.transform.SetParent(parent, false);
                holder.transform.localPosition = pos;
                holder.transform.localEulerAngles = new Vector3(0f, yaw, 0f);

                GameObject go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, holder.transform);
                go.name = "Model";
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one * scale;
                EnsureUrpMaterials(go);
                if (fbxTint.HasValue)
                    ApplyModelTint(go, fbxTint.Value, fbxEmission);
                CenterChildModelXZ(holder.transform, go.transform);
                return holder;
            }
#endif
            GameObject silhouette = BuildMonsterSilhouette(name, parent, pos, body, eye, typeFallback);
            float silhouetteScale = scale / 1.18f;
            if (Mathf.Abs(silhouetteScale - 1f) > 0.01f)
                silhouette.transform.localScale = Vector3.one * silhouetteScale;
            return silhouette;
        }

        private void ApplyModelTint(GameObject root, Color tintColor, Color? emissionTint = null)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] src = r.sharedMaterials;
                Material[] dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    Material m = src[i];
                    Color baseCol = Color.white;
                    Texture mainTex = null;
                    if (m != null)
                    {
                        baseCol = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.color : Color.white);
                        if (m.HasProperty("_BaseMap")) mainTex = m.GetTexture("_BaseMap");
                        else if (m.HasProperty("_MainTex")) mainTex = m.GetTexture("_MainTex");
                    }
                    Color blended = Color.Lerp(baseCol, tintColor, 0.62f);
                    bool hasEm = emissionTint.HasValue;
                    Material tinted = MakeMaterial(blended, hasEm);
                    if (mainTex != null)
                    {
                        if (tinted.HasProperty("_BaseMap")) tinted.SetTexture("_BaseMap", mainTex);
                        if (tinted.HasProperty("_MainTex")) tinted.SetTexture("_MainTex", mainTex);
                    }
                    if (hasEm && tinted.HasProperty("_EmissionColor"))
                    {
                        tinted.EnableKeyword("_EMISSION");
                        tinted.SetColor("_EmissionColor", emissionTint.Value * 0.32f);
                    }
                    dst[i] = tinted;
                }
                r.sharedMaterials = dst;
            }
        }

        private static void ComputeUnitAnchorOffsets(Transform unitHolder, out Vector3 feetLocal, out Vector3 headLocal)
        {
            Vector3 feetW = ComputeActualFeetWorldPos(unitHolder);
            Vector3 headW = ComputeActualHeadWorldPos(unitHolder, feetW);
            feetLocal = unitHolder.InverseTransformPoint(feetW);
            headLocal = unitHolder.InverseTransformPoint(headW);
        }

        private static bool TryExtractMeshVertices(Mesh mesh, out Vector3[] vertices)
        {
            vertices = null;
            if (mesh == null) return false;
            if (mesh.isReadable)
            {
                vertices = mesh.vertices;
                return vertices != null && vertices.Length > 0;
            }
#if UNITY_EDITOR
            using (var meshDataArray = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh))
            {
                if (meshDataArray.Length > 0)
                {
                    var data = meshDataArray[0];
                    int count = data.vertexCount;
                    if (count > 0)
                    {
                        using (var native = new Unity.Collections.NativeArray<Vector3>(count, Unity.Collections.Allocator.Temp))
                        {
                            data.GetVertices(native);
                            vertices = native.ToArray();
                            return true;
                        }
                    }
                }
            }
#endif
            return false;
        }

        private static void ComputeHexTopMetrics(Transform tileRoot, MeshRenderer topRenderer, out Vector3 topCenterLocal, out float worldWidth)
        {
            topCenterLocal = Vector3.zero;
            worldWidth = HexColStep;
            MeshFilter[] mfs = tileRoot.GetComponentsInChildren<MeshFilter>(true);
            float maxY = float.MinValue;
            float minX = float.MaxValue, maxX = float.MinValue;
            var allWorldVerts = new List<Vector3>();

            for (int i = 0; i < mfs.Length; i++)
            {
                if (!TryExtractMeshVertices(mfs[i].sharedMesh, out Vector3[] verts)) continue;
                Transform mt = mfs[i].transform;
                for (int v = 0; v < verts.Length; v++)
                {
                    Vector3 wp = mt.TransformPoint(verts[v]);
                    allWorldVerts.Add(wp);
                    if (wp.y > maxY) maxY = wp.y;
                    if (wp.x < minX) minX = wp.x;
                    if (wp.x > maxX) maxX = wp.x;
                }
            }
            if (allWorldVerts.Count == 0) return;
            worldWidth = Mathf.Max(0.5f, maxX - minX);

            if (topRenderer != null)
            {
                Vector3 bc = topRenderer.bounds.center;
                topCenterLocal = tileRoot.InverseTransformPoint(new Vector3(bc.x, maxY, bc.z));
                return;
            }

            Vector3 sum = Vector3.zero;
            int cnt = 0;
            for (int i = 0; i < allWorldVerts.Count; i++)
            {
                if (allWorldVerts[i].y >= maxY - 0.02f)
                {
                    sum += allWorldVerts[i];
                    cnt++;
                }
            }
            if (cnt > 0)
            {
                Vector3 worldTop = sum / cnt;
                worldTop.y = maxY;
                topCenterLocal = tileRoot.InverseTransformPoint(worldTop);
            }
        }

        private static Vector3 ComputeActualFeetWorldPos(Transform unitHolder)
        {
            MeshFilter[] mfs = unitHolder.GetComponentsInChildren<MeshFilter>(true);
            float minY = float.MaxValue;
            var worldVerts = new List<Vector3>();
            for (int i = 0; i < mfs.Length; i++)
            {
                if (!TryExtractMeshVertices(mfs[i].sharedMesh, out Vector3[] verts)) continue;
                Transform mt = mfs[i].transform;
                for (int v = 0; v < verts.Length; v++)
                {
                    Vector3 wp = mt.TransformPoint(verts[v]);
                    worldVerts.Add(wp);
                    if (wp.y < minY) minY = wp.y;
                }
            }
            if (worldVerts.Count == 0)
            {
                Renderer[] rends = unitHolder.GetComponentsInChildren<Renderer>(true);
                if (rends == null || rends.Length == 0) return unitHolder.position;
                Bounds b = rends[0].bounds;
                for (int r = 1; r < rends.Length; r++) b.Encapsulate(rends[r].bounds);
                return new Vector3(unitHolder.position.x, b.min.y, unitHolder.position.z);
            }

            const float footBandThickness = 0.035f;
            float bMinX = float.MaxValue, bMaxX = float.MinValue;
            float bMinZ = float.MaxValue, bMaxZ = float.MinValue;
            int cnt = 0;
            for (int i = 0; i < worldVerts.Count; i++)
            {
                Vector3 wp = worldVerts[i];
                if (wp.y <= minY + footBandThickness)
                {
                    if (wp.x < bMinX) bMinX = wp.x;
                    if (wp.x > bMaxX) bMaxX = wp.x;
                    if (wp.z < bMinZ) bMinZ = wp.z;
                    if (wp.z > bMaxZ) bMaxZ = wp.z;
                    cnt++;
                }
            }
            if (cnt == 0) return unitHolder.position;
            return new Vector3((bMinX + bMaxX) * 0.5f, minY, (bMinZ + bMaxZ) * 0.5f);
        }

        private static Vector3 ComputeActualHeadWorldPos(Transform unitHolder, Vector3 feetPos)
        {
            MeshFilter[] mfs = unitHolder.GetComponentsInChildren<MeshFilter>(true);
            float maxY = feetPos.y + 1.4f;
            bool found = false;
            for (int i = 0; i < mfs.Length; i++)
            {
                if (!TryExtractMeshVertices(mfs[i].sharedMesh, out Vector3[] verts)) continue;
                Transform mt = mfs[i].transform;
                for (int v = 0; v < verts.Length; v++)
                {
                    float y = mt.TransformPoint(verts[v]).y;
                    if (!found || y > maxY) { maxY = y; found = true; }
                }
            }
            if (!found)
            {
                Renderer[] rends = unitHolder.GetComponentsInChildren<Renderer>(true);
                if (rends != null && rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int r = 1; r < rends.Length; r++) b.Encapsulate(rends[r].bounds);
                    maxY = b.max.y;
                }
            }
            return new Vector3(feetPos.x, maxY, feetPos.z);
        }

        private static void CenterChildModelXZ(Transform holder, Transform child)
        {
            MeshFilter[] mfs = child.GetComponentsInChildren<MeshFilter>(true);
            if (mfs != null && mfs.Length > 0)
            {
                float minY = float.MaxValue;
                var localVerts = new List<Vector3>();
                for (int i = 0; i < mfs.Length; i++)
                {
                    if (!TryExtractMeshVertices(mfs[i].sharedMesh, out Vector3[] verts)) continue;
                    Transform mt = mfs[i].transform;
                    for (int v = 0; v < verts.Length; v++)
                    {
                        Vector3 lpMesh = holder.InverseTransformPoint(mt.TransformPoint(verts[v]));
                        localVerts.Add(lpMesh);
                        if (lpMesh.y < minY) minY = lpMesh.y;
                    }
                }
                if (localVerts.Count > 0)
                {
                    const float footBandThickness = 0.035f;
                    float bMinX = float.MaxValue, bMaxX = float.MinValue;
                    float bMinZ = float.MaxValue, bMaxZ = float.MinValue;
                    int cnt = 0;
                    for (int i = 0; i < localVerts.Count; i++)
                    {
                        Vector3 lpMesh = localVerts[i];
                        if (lpMesh.y <= minY + footBandThickness)
                        {
                            if (lpMesh.x < bMinX) bMinX = lpMesh.x;
                            if (lpMesh.x > bMaxX) bMaxX = lpMesh.x;
                            if (lpMesh.z < bMinZ) bMinZ = lpMesh.z;
                            if (lpMesh.z > bMaxZ) bMaxZ = lpMesh.z;
                            cnt++;
                        }
                    }
                    if (cnt > 0)
                    {
                        Vector3 cp = child.localPosition;
                        // Keep Y untouched (do not lift models / preserve Wisp hover height); center strictly by bottom-band XZ bounds.
                        child.localPosition = new Vector3(cp.x - (bMinX + bMaxX) * 0.5f, cp.y, cp.z - (bMinZ + bMaxZ) * 0.5f);
                        return;
                    }
                }
            }

            Renderer[] rends = child.GetComponentsInChildren<Renderer>(true);
            if (rends == null || rends.Length == 0) return;
            Bounds combined = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) combined.Encapsulate(rends[i].bounds);
            Vector3 localCenter = holder.InverseTransformPoint(combined.center);
            Vector3 lp = child.localPosition;
            child.localPosition = new Vector3(lp.x - localCenter.x, lp.y, lp.z - localCenter.z);
        }

        private GameObject BuildHeroineSilhouette(string name, Transform parent, Vector3 pos, Color outfitColor, Color skinColor, int weaponType, float yaw)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localEulerAngles = new Vector3(0f, yaw, 0f);

            CreateCylinder("UnitRing", root.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.92f, 0.03f, 0.92f), new Color(0.30f, 0.88f, 1.0f), 16, true);
            CreateCylinder("Skirt", root.transform, new Vector3(0f, 0.38f, 0f), new Vector3(0.62f, 0.38f, 0.54f), outfitColor, 8);
            CreateBox("Torso", root.transform, new Vector3(0f, 0.86f, 0f), new Vector3(0.38f, 0.44f, 0.26f), outfitColor * 1.15f);
            CreateSphere("Head", root.transform, new Vector3(0f, 1.32f, 0f), new Vector3(0.36f, 0.38f, 0.36f), skinColor);
            CreateSphere("Hair", root.transform, new Vector3(0f, 1.44f, -0.04f), new Vector3(0.42f, 0.32f, 0.42f), outfitColor * 0.82f);

            if (weaponType == 0)
            {
                CreateBox("Shield", root.transform, new Vector3(-0.36f, 0.78f, 0.16f), new Vector3(0.12f, 0.72f, 0.52f), new Color(0.91f, 0.77f, 0.41f));
                CreateBox("Sword", root.transform, new Vector3(0.34f, 0.92f, 0.18f), new Vector3(0.08f, 0.85f, 0.10f), new Color(0.88f, 0.94f, 1.0f));
            }
            else if (weaponType == 1)
            {
                CreateBox("BladeL", root.transform, new Vector3(-0.34f, 0.84f, 0.18f), new Vector3(0.07f, 0.78f, 0.10f), new Color(0.68f, 1.0f, 0.92f), true);
                CreateBox("BladeR", root.transform, new Vector3(0.34f, 0.84f, 0.18f), new Vector3(0.07f, 0.78f, 0.10f), new Color(0.68f, 1.0f, 0.92f), true);
            }
            else
            {
                CreateCylinder("StaffPole", root.transform, new Vector3(0.34f, 0.95f, 0.12f), new Vector3(0.08f, 0.92f, 0.08f), new Color(0.58f, 0.40f, 0.18f), 8);
                CreateSphere("FlameOrb", root.transform, new Vector3(0.34f, 1.92f, 0.12f), new Vector3(0.28f, 0.28f, 0.28f), new Color(1.0f, 0.54f, 0.18f), true);
            }
            return root;
        }

        private GameObject BuildMonsterSilhouette(string name, Transform parent, Vector3 pos, Color bodyColor, Color eyeColor, int type)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localEulerAngles = new Vector3(0f, 180f, 0f);

            CreateCylinder("EnemyRing", root.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.95f, 0.03f, 0.95f), new Color(0.92f, 0.28f, 0.34f), 16, true);

            if (type == 0)
            {
                CreateBox("Body", root.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.92f, 0.95f, 0.66f), bodyColor);
                CreateBox("ShoulderL", root.transform, new Vector3(-0.62f, 0.88f, 0f), new Vector3(0.38f, 0.42f, 0.48f), bodyColor * 0.85f);
                CreateBox("ShoulderR", root.transform, new Vector3(0.62f, 0.88f, 0f), new Vector3(0.38f, 0.42f, 0.48f), bodyColor * 0.85f);
                CreateSphere("CoreEye", root.transform, new Vector3(0f, 0.86f, 0.34f), new Vector3(0.24f, 0.16f, 0.16f), eyeColor, true);
            }
            else if (type == 1)
            {
                CreateCylinder("Cloak", root.transform, new Vector3(0f, 0.68f, 0f), new Vector3(0.76f, 0.68f, 0.66f), bodyColor, 6);
                CreateBox("Helm", root.transform, new Vector3(0f, 1.48f, 0f), new Vector3(0.46f, 0.46f, 0.46f), bodyColor * 1.15f);
                CreateBox("Visor", root.transform, new Vector3(0f, 1.50f, 0.24f), new Vector3(0.32f, 0.10f, 0.08f), eyeColor, true);
                CreateBox("GreatSword", root.transform, new Vector3(0.56f, 1.02f, 0.22f), new Vector3(0.14f, 1.42f, 0.12f), eyeColor, true);
            }
            else
            {
                CreateSphere("WispCore", root.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.72f, 0.88f, 0.72f), bodyColor, true);
                CreateSphere("WispHalo", root.transform, new Vector3(0f, 1.05f, 0.28f), new Vector3(0.24f, 0.24f, 0.18f), eyeColor, true);
            }
            return root;
        }

        private void EnsureUrpMaterials(GameObject root)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] src = r.sharedMaterials;
                Material[] dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    Material m = src[i];
                    if (m == null) { dst[i] = MakeMaterial(Color.gray, false); continue; }
                    if (m.shader != null && m.shader.name.Contains("Universal Render Pipeline"))
                    {
                        dst[i] = m;
                        continue;
                    }
                    Color baseCol = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.color : Color.white);
                    bool em = m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > 0.05f;
                    dst[i] = MakeMaterial(baseCol, em);
                }
                r.sharedMaterials = dst;
            }
        }

        private GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Color color, bool emissive = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = MakeMaterial(color, emissive);
            DestroyCollider(go);
            return go;
        }

        private GameObject CreateSphere(string name, Transform parent, Vector3 localPos, Vector3 scale, Color color, bool emissive = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = MakeMaterial(color, emissive);
            DestroyCollider(go);
            return go;
        }

        private GameObject CreateCylinder(string name, Transform parent, Vector3 localPos, Vector3 scale, Color color, int sides, bool emissive = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = CreatePrismMesh(0.5f, 1.0f, sides);
            go.AddComponent<MeshRenderer>().sharedMaterial = MakeMaterial(color, emissive);
            return go;
        }

        private GameObject CreateCrystal(string name, Transform parent, Vector3 localPos, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.transform.localEulerAngles = new Vector3(18f, 45f, 12f);
            go.GetComponent<Renderer>().sharedMaterial = MakeMaterial(color, true);
            DestroyCollider(go);
            return go;
        }

        private Material MakeMaterial(Color color, bool emissive)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            Material mat = new Material(sh);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", emissive ? 0.8f : 0.35f);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 0.45f);
            }
            _runtimeMaterials.Add(mat);
            return mat;
        }

        private static void DestroyCollider(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
        }

        private static void ClearChildren(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                GameObject child = root.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }

        private static Mesh CreateHexPrismMesh(float radius, float height)
        {
            return CreatePrismMesh(radius, height, 6);
        }

        private static Mesh CreatePrismMesh(float radius, float height, int sides)
        {
            sides = Mathf.Max(3, sides);
            float halfH = height * 0.5f;
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            verts.Add(new Vector3(0f, halfH, 0f));
            for (int i = 0; i < sides; i++)
            {
                float a = (i * 2f * Mathf.PI / sides) + Mathf.PI / 6f;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, halfH, Mathf.Sin(a) * radius));
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                tris.Add(0);
                tris.Add(1 + next);
                tris.Add(1 + i);
            }

            int botCenter = verts.Count;
            verts.Add(new Vector3(0f, -halfH, 0f));
            for (int i = 0; i < sides; i++)
            {
                float a = (i * 2f * Mathf.PI / sides) + Mathf.PI / 6f;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, -halfH, Mathf.Sin(a) * radius));
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                tris.Add(botCenter);
                tris.Add(botCenter + 1 + i);
                tris.Add(botCenter + 1 + next);
            }

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Vector3 t0 = verts[1 + i];
                Vector3 t1 = verts[1 + next];
                Vector3 b0 = verts[botCenter + 1 + i];
                Vector3 b1 = verts[botCenter + 1 + next];
                int s = verts.Count;
                verts.Add(t0); verts.Add(t1); verts.Add(b1); verts.Add(b0);
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
            }

            Mesh m = new Mesh { name = $"ProceduralPrism_{sides}" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
