using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace HaremSeeker.View3D
{
    /// <summary>
    /// Procedural colored URP 3D Graybox Lobby Diorama and live 20-Hex (10+10) Battle Arena.
    /// Zero external 3D asset dependencies.
    /// </summary>
    public class GrayboxBackdropRig : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private GameObject battleSkyBackdrop;
        [SerializeField] private Transform lobbyRoot;
        [SerializeField] private Transform battleRoot;
        [SerializeField] private Transform towerAnchor;
        [SerializeField] private Transform[] lobbyHeroTransforms = new Transform[3];
        [SerializeField] private Transform[] battleAllyTransforms = new Transform[3];
        [SerializeField] private Transform[] battleEnemyTransforms = new Transform[3];

        private readonly List<Renderer> _enemyRenderers = new List<Renderer>();
        private readonly List<Renderer> _allyRenderers = new List<Renderer>();
        private readonly List<Material> _runtimeMaterials = new List<Material>();
        private Mesh _hexMesh;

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

            ShowLobby();
        }

        private void OnDestroy()
        {
            CleanupMaterials();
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

        public void ShowLobby()
        {
            if (battleSkyBackdrop != null) battleSkyBackdrop.SetActive(false);
            if (lobbyRoot != null) lobbyRoot.gameObject.SetActive(true);
            if (battleRoot != null) battleRoot.gameObject.SetActive(false);
            ApplyCamera(new Vector3(0f, 4.15f, -10.8f), new Vector3(0f, 1.35f, 0.5f), 42f, new Color(0.36f, 0.66f, 0.92f));
            StartIdleBobs();
        }

        public void ShowBattle()
        {
            if (battleSkyBackdrop != null) battleSkyBackdrop.SetActive(true);
            if (lobbyRoot != null) lobbyRoot.gameObject.SetActive(false);
            if (battleRoot != null) battleRoot.gameObject.SetActive(true);
            ApplyCamera(new Vector3(0f, 16.8f, -14.0f), new Vector3(0f, 0.0f, -1.5f), 46f, new Color(0.54f, 0.56f, 0.67f));
            StartIdleBobs();
        }

        public void ShowBackdropSky()
        {
            if (battleSkyBackdrop != null) battleSkyBackdrop.SetActive(false);
            if (lobbyRoot != null) lobbyRoot.gameObject.SetActive(false);
            if (battleRoot != null) battleRoot.gameObject.SetActive(false);
            ApplyCamera(new Vector3(0f, 3.6f, -8.8f), new Vector3(0f, 1.3f, 0.6f), 42f, new Color(0.10f, 0.17f, 0.30f));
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
            if (battleEnemyTransforms == null || idx < 0 || idx >= battleEnemyTransforms.Length) return;
            Transform t = battleEnemyTransforms[idx];
            if (t == null) return;
            t.DOKill(true);
            t.DOShakePosition(0.25f, new Vector3(0.22f, 0.05f, 0.16f), 14, 90f, false, true).SetUpdate(true).SetLink(gameObject);
        }

        public void SetEnemyAlive(int idx, bool alive)
        {
            if (battleEnemyTransforms == null || idx < 0 || idx >= battleEnemyTransforms.Length) return;
            Transform t = battleEnemyTransforms[idx];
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
                // Primitive fallback only if FBX missing
                CreateCylinder("IslandTopHex", parent, new Vector3(0f, -0.05f, 0.6f), new Vector3(6.8f, 0.28f, 5.8f), new Color(0.28f, 0.66f, 0.42f), 6);
                CreateCylinder("IslandRim", parent, new Vector3(0f, -0.18f, 0.6f), new Vector3(7.1f, 0.20f, 6.1f), new Color(0.91f, 0.77f, 0.41f), 6);
            }

            // 3 Blender Heroines facing camera (-Z) cleanly on the front terrace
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
            // Dark sky void base ring under rift
            CreateBox("ArenaRiftGlow", parent, new Vector3(0f, -0.02f, 0f), new Vector3(6.6f, 0.05f, 0.18f), new Color(0.30f, 0.88f, 1.0f), true);

            // Exact 20-Hex layout:
            // Enemy TOP (Z > 0): rows 2-3-2-3 from center to back
            // Ally BOTTOM (Z < 0): rows 3-2-3-2 from center to back
            float colStep = 1.44f;
            float rowStep = 1.24f;
            Color enemyRim = new Color(0.92f, 0.28f, 0.34f);
            Color allyRim = new Color(0.30f, 0.88f, 1.0f);

            Color[] enemyElems = {
                new Color(0.74f, 0.32f, 0.26f), new Color(0.46f, 0.32f, 0.62f),
                new Color(0.68f, 0.48f, 0.24f), new Color(0.38f, 0.36f, 0.48f), new Color(0.78f, 0.28f, 0.32f),
                new Color(0.42f, 0.28f, 0.56f), new Color(0.62f, 0.46f, 0.28f),
                new Color(0.36f, 0.34f, 0.46f), new Color(0.56f, 0.26f, 0.48f), new Color(0.36f, 0.34f, 0.46f)
            };

            int[] enemyRowCounts = { 2, 3, 2, 3 };
            int eIdx = 0;
            for (int r = 0; r < enemyRowCounts.Length; r++)
            {
                int count = enemyRowCounts[r];
                float z = 0.90f + r * rowStep;
                for (int c = 0; c < count; c++)
                {
                    float x = (c - (count - 1) * 0.5f) * colStep;
                    CreateHexTile($"EnemyHex_R{r}_{c}", parent, new Vector3(x, 0f, z), enemyElems[eIdx % enemyElems.Length], enemyRim);
                    eIdx++;
                }
            }

            Color[] allyElems = {
                new Color(0.84f, 0.64f, 0.28f), new Color(0.26f, 0.64f, 0.92f), new Color(0.26f, 0.80f, 0.60f),
                new Color(0.92f, 0.42f, 0.26f), new Color(0.84f, 0.64f, 0.28f),
                new Color(0.26f, 0.64f, 0.92f), new Color(0.56f, 0.62f, 0.72f), new Color(0.26f, 0.80f, 0.60f),
                new Color(0.56f, 0.62f, 0.72f), new Color(0.92f, 0.42f, 0.26f)
            };

            int[] allyRowCounts = { 3, 2, 3, 2 };
            int aIdx = 0;
            for (int r = 0; r < allyRowCounts.Length; r++)
            {
                int count = allyRowCounts[r];
                float z = -0.90f - r * rowStep;
                for (int c = 0; c < count; c++)
                {
                    float x = (c - (count - 1) * 0.5f) * colStep;
                    CreateHexTile($"AllyHex_R{r}_{c}", parent, new Vector3(x, 0f, z), allyElems[aIdx % allyElems.Length], allyRim);
                    aIdx++;
                }
            }

            // Resonance connectors between adjacent matching Ally tiles
            CreateBox("ResonanceLink_1", parent, new Vector3(-0.36f, 0.14f, -1.52f), new Vector3(0.10f, 0.04f, 1.15f), new Color(0.30f, 0.88f, 1.0f), true);
            CreateBox("ResonanceLink_2", parent, new Vector3(1.08f, 0.14f, -1.52f), new Vector3(0.10f, 0.04f, 1.15f), new Color(0.25f, 0.92f, 0.68f), true);

            // ENV_TOWER spire top-center (Blender sculpted tower, scaled cleanly so top crystal clears KNIGHT badge!)
            GameObject tower = new GameObject("ENV_TOWER");
            tower.transform.SetParent(parent, false);
            tower.transform.localPosition = new Vector3(0f, 0.0f, 5.55f);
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
                CreateCylinder("TowerBase", tower.transform, new Vector3(0f, 0.4f, 0f), new Vector3(1.4f, 0.4f, 1.4f), new Color(0.26f, 0.34f, 0.50f), 6);
                CreateCrystal("TowerCrystal", tower.transform, new Vector3(0f, 1.45f, 0f), new Vector3(0.45f, 0.85f, 0.45f), new Color(0.30f, 0.88f, 1.0f));
            }
            towerAnchor = tower.transform;

            // 3 Blender Heroines facing UP (+Z)
            battleAllyTransforms = new Transform[3];
            battleAllyTransforms[0] = SpawnUnitModel("Ally_0_Aurelia", "Assets/Art/Models/SM_Hero_Knight.fbx", parent,
                new Vector3(-1.44f, 0.02f, -0.90f), 1.02f, 0f, new Color(0.92f, 0.76f, 0.34f), new Color(0.95f, 0.85f, 0.72f), 0).transform;
            battleAllyTransforms[1] = SpawnUnitModel("Ally_1_Ignis", "Assets/Art/Models/SM_Hero_FlameMage.fbx", parent,
                new Vector3(0f, 0.02f, -2.14f), 1.04f, 0f, new Color(0.95f, 0.38f, 0.24f), new Color(0.96f, 0.86f, 0.76f), 2).transform;
            battleAllyTransforms[2] = SpawnUnitModel("Ally_2_Sylpha", "Assets/Art/Models/SM_Hero_BladeDancer.fbx", parent,
                new Vector3(1.44f, 0.02f, -0.90f), 1.02f, 0f, new Color(0.25f, 0.84f, 0.64f), new Color(0.95f, 0.86f, 0.78f), 1).transform;

            // 3 Blender Monsters facing DOWN (-Z)
            battleEnemyTransforms = new Transform[3];
            battleEnemyTransforms[0] = SpawnMonsterModel("Enemy_0_Golem", "Assets/Art/Models/SM_Enemy_Golem.fbx", parent,
                new Vector3(-1.44f, 0.02f, 2.14f), 1.02f, 180f, new Color(0.72f, 0.42f, 0.26f), new Color(1.0f, 0.68f, 0.24f), 0).transform;
            battleEnemyTransforms[1] = SpawnMonsterModel("Enemy_1_ShadowKnight", "Assets/Art/Models/SM_Enemy_Knight.fbx", parent,
                new Vector3(0f, 0.02f, 3.38f), 1.04f, 180f, new Color(0.46f, 0.32f, 0.68f), new Color(1.0f, 0.34f, 0.42f), 1).transform;
            battleEnemyTransforms[2] = SpawnMonsterModel("Enemy_2_VoidWisp", "Assets/Art/Models/SM_Enemy_Wisp.fbx", parent,
                new Vector3(1.44f, 0.02f, 2.14f), 1.02f, 180f, new Color(0.66f, 0.34f, 0.94f), new Color(0.94f, 0.76f, 1.0f), 2).transform;
        }

        private GameObject BuildHeroineSilhouette(string name, Transform parent, Vector3 pos, Color outfitColor, Color skinColor, int weaponType, float yaw)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localEulerAngles = new Vector3(0f, yaw, 0f);

            // Base halo ring
            CreateCylinder("UnitRing", root.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.92f, 0.03f, 0.92f), new Color(0.30f, 0.88f, 1.0f), 16, true);
            // Skirt/cloak
            CreateCylinder("Skirt", root.transform, new Vector3(0f, 0.38f, 0f), new Vector3(0.62f, 0.38f, 0.54f), outfitColor, 8);
            // Torso
            CreateBox("Torso", root.transform, new Vector3(0f, 0.86f, 0f), new Vector3(0.38f, 0.44f, 0.26f), outfitColor * 1.15f);
            // Head
            CreateSphere("Head", root.transform, new Vector3(0f, 1.32f, 0f), new Vector3(0.36f, 0.38f, 0.36f), skinColor);
            // Hair crown
            CreateSphere("Hair", root.transform, new Vector3(0f, 1.44f, -0.04f), new Vector3(0.42f, 0.32f, 0.42f), outfitColor * 0.82f);

            if (weaponType == 0) // Shield Paladin
            {
                CreateBox("Shield", root.transform, new Vector3(-0.36f, 0.78f, 0.16f), new Vector3(0.12f, 0.72f, 0.52f), new Color(0.91f, 0.77f, 0.41f));
                CreateBox("Sword", root.transform, new Vector3(0.34f, 0.92f, 0.18f), new Vector3(0.08f, 0.85f, 0.10f), new Color(0.88f, 0.94f, 1.0f));
            }
            else if (weaponType == 1) // Dual Blades
            {
                CreateBox("BladeL", root.transform, new Vector3(-0.34f, 0.84f, 0.18f), new Vector3(0.07f, 0.78f, 0.10f), new Color(0.68f, 1.0f, 0.92f), true);
                CreateBox("BladeR", root.transform, new Vector3(0.34f, 0.84f, 0.18f), new Vector3(0.07f, 0.78f, 0.10f), new Color(0.68f, 1.0f, 0.92f), true);
            }
            else // Flame Staff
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

            if (type == 0) // Golem
            {
                CreateBox("Body", root.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.92f, 0.95f, 0.66f), bodyColor);
                CreateBox("ShoulderL", root.transform, new Vector3(-0.62f, 0.88f, 0f), new Vector3(0.38f, 0.42f, 0.48f), bodyColor * 0.85f);
                CreateBox("ShoulderR", root.transform, new Vector3(0.62f, 0.88f, 0f), new Vector3(0.38f, 0.42f, 0.48f), bodyColor * 0.85f);
                CreateSphere("CoreEye", root.transform, new Vector3(0f, 0.86f, 0.34f), new Vector3(0.24f, 0.16f, 0.16f), eyeColor, true);
            }
            else if (type == 1) // Shadow Knight
            {
                CreateCylinder("Cloak", root.transform, new Vector3(0f, 0.68f, 0f), new Vector3(0.76f, 0.68f, 0.66f), bodyColor, 6);
                CreateBox("Helm", root.transform, new Vector3(0f, 1.48f, 0f), new Vector3(0.46f, 0.46f, 0.46f), bodyColor * 1.15f);
                CreateBox("Visor", root.transform, new Vector3(0f, 1.50f, 0.24f), new Vector3(0.32f, 0.10f, 0.08f), eyeColor, true);
                CreateBox("GreatSword", root.transform, new Vector3(0.56f, 1.02f, 0.22f), new Vector3(0.14f, 1.42f, 0.12f), eyeColor, true);
            }
            else // Void Wisp
            {
                CreateSphere("WispCore", root.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.72f, 0.88f, 0.72f), bodyColor, true);
                CreateSphere("WispHalo", root.transform, new Vector3(0f, 1.05f, 0.28f), new Vector3(0.24f, 0.24f, 0.18f), eyeColor, true);
            }
            return root;
        }

        private void BuildForgeAnvil(Transform parent, Vector3 pos)
        {
            GameObject g = new GameObject("Station_Forge");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            CreateBox("AnvilBase", g.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.75f, 0.44f, 0.45f), new Color(0.28f, 0.30f, 0.36f));
            CreateBox("AnvilTop", g.transform, new Vector3(0f, 0.56f, 0f), new Vector3(1.05f, 0.26f, 0.40f), new Color(0.48f, 0.52f, 0.58f));
            CreateSphere("ForgeGlow", g.transform, new Vector3(0.32f, 0.78f, 0f), new Vector3(0.28f, 0.28f, 0.28f), new Color(1.0f, 0.48f, 0.18f), true);
        }

        private void BuildCrystalLectern(Transform parent, Vector3 pos)
        {
            GameObject g = new GameObject("Station_Lectern");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            CreateCylinder("Pedestal", g.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.55f, 0.45f, 0.55f), new Color(0.84f, 0.88f, 0.94f), 6);
            CreateCrystal("LecternCrystal", g.transform, new Vector3(0f, 1.18f, 0f), new Vector3(0.42f, 0.68f, 0.42f), new Color(0.30f, 0.88f, 1.0f));
        }

        private void BuildExpeditionTent(Transform parent, Vector3 pos)
        {
            GameObject g = new GameObject("Station_Tent");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            CreateCylinder("TentBody", g.transform, new Vector3(0f, 0.65f, 0f), new Vector3(1.4f, 0.65f, 1.4f), new Color(0.92f, 0.86f, 0.72f), 4);
            CreateBox("TentBanner", g.transform, new Vector3(-0.75f, 1.05f, 0f), new Vector3(0.08f, 0.95f, 0.36f), new Color(0.22f, 0.54f, 0.86f));
        }

        private void CreateHexTile(string name, Transform parent, Vector3 pos, Color topColor, Color rimColor)
        {
#if UNITY_EDITOR
            GameObject hexPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_HexTile_Beveled.fbx");
            if (hexPrefab != null)
            {
                GameObject tile = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(hexPrefab, parent);
                tile.name = name;
                tile.transform.localPosition = pos;
                tile.transform.localScale = new Vector3(1.24f, 1.15f, 1.24f);
                Renderer[] rends = tile.GetComponentsInChildren<Renderer>(true);
                foreach (var r in rends)
                {
                    Material[] mats = r.sharedMaterials;
                    Material[] next = new Material[mats.Length];
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string mName = mats[i] != null ? mats[i].name : "";
                        if (mName.Contains("Mat_Rim"))
                            next[i] = MakeMaterial(rimColor, true);
                        else if (mName.Contains("Mat_Top"))
                            next[i] = MakeMaterial(topColor, false);
                        else
                            next[i] = MakeMaterial(new Color(0.28f, 0.30f, 0.36f), false);
                    }
                    r.sharedMaterials = next;
                }
                return;
            }
#endif
            GameObject ftile = new GameObject(name);
            ftile.transform.SetParent(parent, false);
            ftile.transform.localPosition = pos;

            GameObject rim = new GameObject("Rim");
            rim.transform.SetParent(ftile.transform, false);
            rim.transform.localScale = new Vector3(1.06f, 0.82f, 1.06f);
            rim.AddComponent<MeshFilter>().sharedMesh = _hexMesh;
            rim.AddComponent<MeshRenderer>().sharedMaterial = MakeMaterial(rimColor, true);

            GameObject top = new GameObject("Face");
            top.transform.SetParent(ftile.transform, false);
            top.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            top.transform.localScale = new Vector3(0.96f, 0.85f, 0.96f);
            top.AddComponent<MeshFilter>().sharedMesh = _hexMesh;
            top.AddComponent<MeshRenderer>().sharedMaterial = MakeMaterial(topColor, false);
        }

        private GameObject SpawnUnitModel(string name, string fbxPath, Transform parent, Vector3 pos, float scale, float yaw, Color outfit, Color skin, int weaponFallback)
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (prefab != null)
            {
                GameObject go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
                go.name = name;
                go.transform.localPosition = pos;
                go.transform.localEulerAngles = new Vector3(0f, yaw, 0f);
                go.transform.localScale = Vector3.one * scale;
                EnsureUrpMaterials(go);
                return go;
            }
#endif
            return BuildHeroineSilhouette(name, parent, pos, outfit, skin, weaponFallback, yaw);
        }

        private GameObject SpawnMonsterModel(string name, string fbxPath, Transform parent, Vector3 pos, float scale, float yaw, Color body, Color eye, int typeFallback)
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (prefab != null)
            {
                GameObject go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
                go.name = name;
                go.transform.localPosition = pos;
                go.transform.localEulerAngles = new Vector3(0f, yaw, 0f);
                go.transform.localScale = Vector3.one * scale;
                EnsureUrpMaterials(go);
                return go;
            }
#endif
            return BuildMonsterSilhouette(name, parent, pos, body, eye, typeFallback);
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

            // Top cap center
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

            // Bottom cap center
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

            // Side quads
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
