#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Blinkstrike.EditorTools
{
    /// <summary>Builds Level_1..Level_5 from the Creepy_Cat sci-fi kit.</summary>
    public static class SciFiLevelBuilder
    {
        // ---------- Paths ----------
        const string KitRoot = "Assets/Creepy_Cat/3D Scifi Kit Starter Kit_HD/Prefabs/";
        const string PlayerPath = "Assets/Prefabs/Player.prefab";
        const string GruntPath = "Assets/Prefabs/Grunt.prefab";
        const string ScenesDir = "Assets/Scenes/";
        const string MatDir = "Assets/Materials/SciFi";

        // ---------- Sizes ----------
        const float Cell = 6f, WallH = 4f, DeckH = 3f;
        // If the wall relief ends up on the OUTSIDE of the rooms, set this to true
        const bool FlipWalls = true;

        // ---------- Colors (tweak the style here) ----------
        static readonly Color FloorC = new Color(0.05f, 0.08f, 0.15f);
        static readonly Color WallC = new Color(0.09f, 0.14f, 0.27f);
        static readonly Color RoofC = new Color(0.04f, 0.06f, 0.12f);
        static readonly Color DeckC = new Color(0.14f, 0.24f, 0.50f);
        static readonly Color CoverC = new Color(0.20f, 0.32f, 0.60f);
        static readonly Color ExitC = new Color(0.10f, 0.90f, 1.00f);
        static readonly Color LightC = new Color(0.45f, 0.65f, 1.00f);

        // ---------- Level maps (top row = north) ----------
        // . empty   F floor   S start   X exit   c cover   G grunt   H shotgunner (+cover)
        // T turret  P deck    N sniper on deck   ^ stairs going north (up to the deck)
        class LevelDef { public string Name; public string[] Rows; public int[][] Tall; }

        static readonly LevelDef[] Levels =
        {
            // 1: grunts only, short
            new LevelDef { Name = "Level_1", Rows = new[] {
                "....FcG.....",
                "SFFGFFFFFGFX",
                "....FcG....." } },

            // 2: + shotgunners, bigger
            new LevelDef { Name = "Level_2", Rows = new[] {
                "..FcG..FHF.H..",
                "SFFFFFFFFFFFFX",
                "..FGF..FcFG..." } },

            // 3: + turrets, two big rooms
            new LevelDef { Name = "Level_3", Rows = new[] {
                "...FFFFF...FFF..",
                "...FcGcF...FTF..",
                "SFFFFFFFGFFFFFFX",
                "...FHFF...FGFF..",
                "...FFFF...FFFF.." } },

            // 4: + snipers on a deck (tall room with stairs)
            new LevelDef { Name = "Level_4", Rows = new[] {
                "...FcG............",
                "SFFFFFFF..........",
                "...FcG.F..........",
                ".......G.NPN......",
                ".......FFFF^....FF",
                ".........HFHFFTFFX",
                "................FF" },
                Tall = new[] { new[] { 9, 1, 11, 3 } } },

            // 5: the same plus a second tall room, everything bigger
            new LevelDef { Name = "Level_5", Rows = new[] {
                "...FcG............" + "............",
                "SFFFFFFF.........." + "............",
                "...FcG.F.........." + "............",
                ".......G.NPN......" + "....NDN.....",      // было ....NPN.....
                ".......FFFF^....FF" + "F...FFF.....",      // было F...FF^.....  (лестницы нет)
                ".........HFHFFTFFF" + "FGFFHFHFFTFF",      // было ...FTFX  (старый выход убран)
                "................FF" + "G..........." },
                Tall = new[] { new[] { 9, 1, 11, 3 }, new[] { 22, 1, 24, 3 } } },
        };

        // ---------- Grid state ----------
        static char[,] _g;
        static bool[,] _tall;
        static int _w, _h;
        static float T = 2f;   // wall thickness, measured from the prefab

        static char Ch(int x, int z) { return (x < 0 || z < 0 || x >= _w || z >= _h) ? '.' : _g[x, z]; }
        static int Hgt(int x, int z) { return Ch(x, z) == '.' ? 0 : (_tall[x, z] ? 2 : 1); }

        static readonly int[] DX = { 0, 1, 0, -1 };   // N E S W
        static readonly int[] DZ = { 1, 0, -1, 0 };

        // Is there a wall on edge `dir` of cell (x,z) at layer k?
        static bool WallAt(int x, int z, int dir, int k)
        {
            int hc = Hgt(x, z);
            if (hc <= k) return false;
            return k >= Hgt(x + DX[dir], z + DZ[dir]);
        }

        // ---------- Menu ----------
        [MenuItem("Blinkstrike/Build All SciFi Levels")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            for (int i = 0; i < Levels.Length; i++)
            {
                EditorUtility.DisplayProgressBar("Building levels", Levels[i].Name, (float)i / Levels.Length);
                BuildLevel(Levels[i]);
            }
            EditorUtility.ClearProgressBar();
            UpdateBuildSettings();
            EditorSceneManager.OpenScene(ScenesDir + Levels[0].Name + ".unity");
            Debug.Log("All 5 levels built and added to Build Settings.");
        }

        [MenuItem("Blinkstrike/Build Single Level/Level 1")] static void B1() { BuildOne(0); }
        [MenuItem("Blinkstrike/Build Single Level/Level 2")] static void B2() { BuildOne(1); }
        [MenuItem("Blinkstrike/Build Single Level/Level 3")] static void B3() { BuildOne(2); }
        [MenuItem("Blinkstrike/Build Single Level/Level 4")] static void B4() { BuildOne(3); }
        [MenuItem("Blinkstrike/Build Single Level/Level 5")] static void B5() { BuildOne(4); }

        static void BuildOne(int i)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildLevel(Levels[i]);
            UpdateBuildSettings();
        }

        // ---------- Level build ----------
        static void BuildLevel(LevelDef d)
        {
            // grid
            _h = d.Rows.Length;
            _w = 0;
            foreach (string r in d.Rows) _w = Mathf.Max(_w, r.Length);
            _g = new char[_w, _h];
            _tall = new bool[_w, _h];
            for (int row = 0; row < _h; row++)
                for (int x = 0; x < _w; x++)
                    _g[x, _h - 1 - row] = x < d.Rows[row].Length ? d.Rows[row][x] : '.';
            if (d.Tall != null)
                foreach (int[] t in d.Tall)
                    for (int x = t[0]; x <= t[2]; x++)
                        for (int z = t[1]; z <= t[3]; z++)
                            if (x < _w && z < _h) _tall[x, z] = true;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // prefabs
            GameObject floorP = LoadKit("Floors/Floor_Squared_01_6x6.prefab");
            GameObject longP = LoadKit("Walls/Wall_Simple_01_Long.prefab");
            GameObject halfP = LoadKit("Walls/Wall_Simple_01_Half.prefab");
            GameObject sqP = LoadKit("Walls/Wall_Simple_01_Squared.prefab");
            if (floorP == null || longP == null || halfP == null || sqP == null)
            {
                Debug.LogError("Kit prefabs not found. Check KitRoot in SciFiLevelBuilder.cs");
                return;
            }
            T = Mathf.Max(0.5f, Measure(longP, true));

            // materials
            Material mFloor = Mat("SciFi_Floor", FloorC, false);
            Material mWall = Mat("SciFi_Wall", WallC, false);
            Material mRoof = Mat("SciFi_Roof", RoofC, false);
            Material mDeck = Mat("SciFi_Deck", DeckC, false);
            Material mCover = Mat("SciFi_Cover", CoverC, false);
            Material mExit = Mat("SciFi_Exit", ExitC, true);

            var shell = new GameObject("Shell").transform;
            var lights = new GameObject("Lights").transform;
            var enemies = new GameObject("Enemies").transform;

            Vector3 start = Vector3.zero;
            bool hasStart = false;

            // ---- cells: floor, roof, deck, props ----
            for (int x = 0; x < _w; x++)
            {
                for (int z = 0; z < _h; z++)
                {
                    char c = Ch(x, z);
                    if (c == '.') continue;
                    float cx = x * Cell + Cell / 2f, cz = z * Cell + Cell / 2f;
                    int hh = Hgt(x, z);

                    PlaceFloor(floorP, shell, cx, cz, mFloor);
                    Collider(shell, new Vector3(cx, -0.5f, cz), new Vector3(Cell, 1f, Cell));

                    Cube(shell, "Roof", new Vector3(cx, hh * WallH + 0.2f, cz), new Vector3(Cell, 0.4f, Cell), mRoof, false);

                    if (c == 'P' || c == 'N' || c == 'D')
                        Cube(shell, "Deck", new Vector3(cx, DeckH - 0.25f, cz), new Vector3(Cell, 0.5f, Cell), mDeck, true);

                    if (c == 'c')
                        Cube(shell, "Cover", new Vector3(cx, 0.7f, cz), new Vector3(2f, 1.4f, 2f), mCover, true);

                    if (c == '^') BuildStairs(shell, cx, z * Cell, mDeck);

                    if (c == 'S') { start = new Vector3(cx, 0.1f, cz); hasStart = true; }
                    if (c == 'X') BuildExit(shell, lights, cx, cz, 0f, mExit);
                    if (c == 'D') BuildExit(shell, lights, cx, cz, DeckH, mExit);

                    // enemies
                    if (c == 'G') SpawnEnemy(enemies, new Vector3(cx, 0.1f, cz), EnemyKind.Grunt);
                    if (c == 'H')
                    {
                        SpawnEnemy(enemies, new Vector3(cx, 0.1f, cz), EnemyKind.Shotgunner);
                        Cube(shell, "Cover", new Vector3(cx + 1.7f, 0.6f, cz + 1.7f), new Vector3(1.4f, 1.2f, 1.4f), mCover, true);
                    }
                    if (c == 'T') SpawnEnemy(enemies, new Vector3(cx, 0.1f, cz), EnemyKind.Turret);
                    if (c == 'N') SpawnEnemy(enemies, new Vector3(cx, DeckH + 0.1f, cz), EnemyKind.Sniper);

                    // light every other cell
                    if ((x + z) % 2 == 0)
                        PointLight(lights, new Vector3(cx, hh * WallH - 0.8f, cz), LightC, 1.6f, 11f);
                }
            }

            // ---- walls ----
            for (int x = 0; x < _w; x++)
            {
                for (int z = 0; z < _h; z++)
                {
                    int hh = Hgt(x, z);
                    for (int k = 0; k < hh; k++)
                    {
                        float x0 = x * Cell, x1 = x0 + Cell, z0 = z * Cell, z1 = z0 + Cell;
                        float baseY = k * WallH;

                        for (int dir = 0; dir < 4; dir++)
                        {
                            if (!WallAt(x, z, dir, k)) continue;
                            bool alongX = dir == 0 || dir == 2;
                            float a0 = alongX ? x0 : z0;
                            float a1 = alongX ? x1 : z1;

                            // E/W walls are trimmed where a N/S wall of the diagonal cell covers the corner
                            if (!alongX)
                            {
                                int dx = DX[dir];
                                if (WallAt(x + dx, z - 1, 0, k)) a0 += T;
                                if (WallAt(x + dx, z + 1, 2, k)) a1 -= T;
                            }
                            float len = a1 - a0;
                            if (len < 0.3f) continue;

                            float edge = dir == 0 ? z1 : dir == 1 ? x1 : dir == 2 ? z0 : x0;
                            GameObject p = len >= 5f ? longP : (len >= 3f ? halfP : sqP);
                            PlaceWall(p, shell, dir, edge, (a0 + a1) / 2f, len, WallH, baseY, mWall);
                        }

                        // convex corner pillars
                        bool n = WallAt(x, z, 0, k), e = WallAt(x, z, 1, k), s = WallAt(x, z, 2, k), w = WallAt(x, z, 3, k);
                        float py = baseY + WallH / 2f;
                        if (n && e) Cube(shell, "Pillar", new Vector3(x1 + T / 2f, py, z1 + T / 2f), new Vector3(T, WallH, T), mWall, true);
                        if (n && w) Cube(shell, "Pillar", new Vector3(x0 - T / 2f, py, z1 + T / 2f), new Vector3(T, WallH, T), mWall, true);
                        if (s && e) Cube(shell, "Pillar", new Vector3(x1 + T / 2f, py, z0 - T / 2f), new Vector3(T, WallH, T), mWall, true);
                        if (s && w) Cube(shell, "Pillar", new Vector3(x0 - T / 2f, py, z0 - T / 2f), new Vector3(T, WallH, T), mWall, true);
                    }
                }
            }

            // ---- atmosphere ----
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.16f, 0.30f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.03f, 0.05f, 0.12f);
            RenderSettings.fogDensity = 0.025f;

            // ---- player + game systems ----
            if (hasStart) SpawnPlayer(start);
            else Debug.LogError(d.Name + ": no 'S' (start) in the map!");

            var game = new GameObject("Game").AddComponent<GameManager>();
            var so = new SerializedObject(game);
            var win = so.FindProperty("_winWhenAllEnemiesDead");
            if (win != null) { win.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
            new GameObject("HUD").AddComponent<Hud>();

            // ---- navmesh ----
            BakeNavMesh(shell.gameObject, d.Name);

            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            EditorSceneManager.SaveScene(scene, ScenesDir + d.Name + ".unity");
            AssetDatabase.SaveAssets();
        }

        // ---------- Pieces ----------
        static void PlaceFloor(GameObject prefab, Transform parent, float cx, float cz, Material m)
        {
            var go = Spawn(prefab, parent, m);
            Bounds b = GetBounds(go);
            Vector3 sc = Vector3.one;
            if (b.size.x > 0.1f) sc.x = Cell / b.size.x;
            if (b.size.z > 0.1f) sc.z = Cell / b.size.z;
            go.transform.localScale = sc;
            b = GetBounds(go);
            go.transform.position += new Vector3(cx - b.center.x, -b.max.y, cz - b.center.z);
        }

        static void PlaceWall(GameObject prefab, Transform parent, int dir, float edge, float along,
                              float length, float height, float baseY, Material m)
        {
            var go = Spawn(prefab, parent, m);
            Bounds b0 = GetBounds(go);
            bool longIsX = b0.size.x >= b0.size.z;

            Vector3 sc = Vector3.one;
            if (longIsX) sc.x = length / b0.size.x; else sc.z = length / b0.size.z;
            sc.y = height / Mathf.Max(0.01f, b0.size.y);
            go.transform.localScale = sc;

            float[] front = { 180f, -90f, 0f, 90f };   // N E S W: relief faces inside
            float rot = front[dir] + (longIsX ? 0f : 90f) + (FlipWalls ? 180f : 0f);
            go.transform.localRotation = Quaternion.Euler(0f, rot, 0f);

            Bounds b = GetBounds(go);
            Vector3 d = new Vector3(0f, baseY - b.min.y, 0f);
            switch (dir)
            {
                case 0: d.z = edge - b.min.z; d.x = along - b.center.x; break;
                case 2: d.z = edge - b.max.z; d.x = along - b.center.x; break;
                case 1: d.x = edge - b.min.x; d.z = along - b.center.z; break;
                default: d.x = edge - b.max.x; d.z = along - b.center.z; break;
            }
            go.transform.position += d;
            b = GetBounds(go);
            Collider(parent, b.center, b.size);
        }

        static void BuildStairs(Transform shell, float cx, float zStart, Material m)
        {
            const int steps = 12;
            const float rise = 0.25f, run = 0.5f, width = 3f;
            for (int i = 0; i < steps; i++)
            {
                float hgt = rise * (i + 1);
                Cube(shell, "Step", new Vector3(cx, hgt / 2f, zStart + run * i + run / 2f), new Vector3(width, hgt, run), m, true);
            }
        }

        static void BuildExit(Transform shell, Transform lights, float cx, float cz, float y, Material m)
            {
                Cube(shell, "ExitPad", new Vector3(cx, y + 0.05f, cz), new Vector3(4f, 0.1f, 4f), m, false);
                var go = new GameObject("Exit");
                go.transform.SetParent(shell, false);
                go.transform.position = new Vector3(cx, y + 1.5f, cz);
                var bc = go.AddComponent<BoxCollider>();
                bc.size = new Vector3(4f, 3f, 4f);
                bc.isTrigger = true;
                go.AddComponent<ExitZone>();
                PointLight(lights, new Vector3(cx, y + 2f, cz), ExitC, 4f, 8f);
            }

        // ---------- Spawning ----------
        static void SpawnEnemy(Transform parent, Vector3 pos, EnemyKind kind)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GruntPath);
            if (prefab == null) { Debug.LogError("Grunt prefab not found: " + GruntPath); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            var grunt = go.GetComponent<Grunt>();
            if (grunt != null) { grunt.Kind = kind; EditorUtility.SetDirty(grunt); }
            go.name = kind.ToString();
        }

        static void SpawnPlayer(Vector3 pos)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
            if (prefab == null) { Debug.LogError("Player prefab not found: " + PlayerPath); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);   // face east

            // out-of-bounds respawn distance must cover the whole level
            var pc = go.GetComponent<PlayerController>();
            if (pc != null)
            {
                var so = new SerializedObject(pc);
                var p = so.FindProperty("_maxDistanceFromOrigin");
                if (p != null)
                {
                    p.floatValue = Mathf.Max(_w, _h) * Cell * 1.6f + 60f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        // ---------- NavMesh (AI Navigation, via reflection) ----------
        static void BakeNavMesh(GameObject shell, string levelName)
        {
            var type = System.Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
            if (type == null)
            {
                Debug.LogWarning("AI Navigation package not found: Grunts will not be able to walk. Package Manager -> AI Navigation.");
                return;
            }
            var surface = shell.AddComponent(type);
            SetEnum(surface, "collectObjects", "Children");
            SetEnum(surface, "useGeometry", "PhysicsColliders");
            type.GetMethod("BuildNavMesh").Invoke(surface, null);

            var dataProp = type.GetProperty("navMeshData");
            var data = dataProp != null ? dataProp.GetValue(surface) as Object : null;
            if (data != null && !AssetDatabase.Contains(data))
            {
                string path = ScenesDir + levelName + "_NavMesh.asset";
                if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(data, path);
            }
        }

        static void SetEnum(object o, string prop, string value)
        {
            var p = o.GetType().GetProperty(prop);
            if (p != null) p.SetValue(o, System.Enum.Parse(p.PropertyType, value));
            else Debug.LogWarning("NavMeshSurface property not found: " + prop);
        }

        // ---------- Build Settings ----------
        static void UpdateBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            string menu = ScenesDir + "MainMenu.unity";
            if (File.Exists(menu)) list.Add(new EditorBuildSettingsScene(menu, true));
            foreach (var lvl in Levels)
            {
                string p = ScenesDir + lvl.Name + ".unity";
                if (File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
            }
            foreach (var s in EditorBuildSettings.scenes)
                if (!list.Exists(x => x.path == s.path) && File.Exists(s.path)) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ---------- Helpers ----------
        static GameObject LoadKit(string rel) { return AssetDatabase.LoadAssetAtPath<GameObject>(KitRoot + rel); }

        static GameObject Spawn(GameObject prefab, Transform parent, Material m)
        {
            var go = (GameObject)Object.Instantiate(prefab, parent);
            go.name = prefab.name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            foreach (var c in go.GetComponentsInChildren<UnityEngine.Collider>()) Object.DestroyImmediate(c);
            foreach (var l in go.GetComponentsInChildren<Light>())
                l.shadows = LightShadows.None;
            Paint(go, m);
            return go;
        }

        // Thickness (shorter horizontal side) of a prefab
        static float Measure(GameObject prefab, bool thickness)
        {
            var go = (GameObject)Object.Instantiate(prefab);
            Bounds b = GetBounds(go);
            Object.DestroyImmediate(go);
            return thickness ? Mathf.Min(b.size.x, b.size.z) : Mathf.Max(b.size.x, b.size.z);
        }

        static Bounds GetBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void Paint(GameObject go, Material m)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < arr.Length; i++) arr[i] = m;
                r.sharedMaterials = arr;
            }
        }

        static GameObject Cube(Transform parent, string name, Vector3 center, Vector3 size, Material m, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            Paint(go, m);
            if (!collider) Object.DestroyImmediate(go.GetComponent<UnityEngine.Collider>());
            return go;
        }

        static void Collider(Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject("Collider");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
        }

        static void PointLight(Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        static Material Mat(string name, Color color, bool emissive)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Materials", "SciFi");
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0.15f);
            m.SetFloat("_Metallic", 0f);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * 2f);
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
#endif