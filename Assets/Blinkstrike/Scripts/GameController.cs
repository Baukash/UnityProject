using UnityEngine;
using UnityEngine.InputSystem;

namespace Blinkstrike
{
    public sealed class GameController : MonoBehaviour
    {
        public static GameController Instance { get; private set; }
        public PlayerController Player { get; private set; }
        public GameObject World { get; private set; }
        public Material EffectMaterial { get; private set; }
        public Material ProjectileMaterial { get; private set; }
        public int Level { get; private set; }
        public float Sensitivity = 1.5f;
        public bool IsPlaying => state == State.Playing;
        enum State { Menu, Playing, Paused, Failed, Complete, Settings }
        State state;
        Material floorMaterial, wallMaterial, accentMaterial;
        readonly Material[] enemyMaterials = new Material[4];
        readonly string[] names = { "01 / FIRST CONTACT", "02 / BREAK THE LINE", "03 / BLINKSTRIKE", "04 / CROSSFIRE" };
        readonly float[] targets = { 8, 12, 16, 22 };
        int enemies, unlocked;
        float elapsed, volume = .7f;
        Camera menuCamera;
        GUIStyle title, subtitle, label, button;
        public Shader SurfaceShader;
        public Shader TrailShader;
        AudioSource audioSource;
        AudioClip shotSound;
        void Awake()
        {
            Instance = this;
            Sensitivity = PlayerPrefs.GetFloat("Blinkstrike.Sensitivity", 1.5f);
            volume = PlayerPrefs.GetFloat("Blinkstrike.Volume", .7f);
            AudioListener.volume = volume;
            unlocked = Mathf.Clamp(PlayerPrefs.GetInt("Blinkstrike.Unlocked", 0), 0, 3);
            floorMaterial = Material(new Color(.045f, .07f, .11f));
            wallMaterial = Material(new Color(.12f, .18f, .24f));
            accentMaterial = Material(new Color(.02f, .7f, .85f));
            Color[] colors = { new Color(1, .3f, .2f), new Color(1, .65f, .1f), new Color(.85f, .15f, .7f), new Color(.5f, .4f, 1) };
            for (int i = 0; i < 4; i++) enemyMaterials[i] = Material(colors[i]);
            EffectMaterial = new Material(TrailShader != null ? TrailShader : Shader.Find("Sprites/Default"));
            audioSource = gameObject.AddComponent<AudioSource>();
            shotSound = AudioClip.Create("Pulse shot", 4410, 1, 44100, false);
            var samples = new float[4410];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / 44100f;
                samples[i] = Mathf.Sin(t * (900 - t * 6000) * Mathf.PI * 2) * Mathf.Exp(-t * 45) * .3f;
            }
            shotSound.SetData(samples, 0);
            ProjectileMaterial = Material(new Color(1, .15f, .1f));
            RenderSettings.ambientLight = new Color(.5f, .6f, .7f);
            var lightObject = new GameObject("Arena light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.6f;
            lightObject.transform.rotation = Quaternion.Euler(55, -30, 0);
            menuCamera = new GameObject("Menu camera").AddComponent<Camera>();
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = new Color(.025f, .04f, .07f);
            ChangeState(State.Menu);
        }
        Material Material(Color color)
        {
            var material = new Material(SurfaceShader != null ? SurfaceShader : Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            return material;
        }
        void Update()
        {
            if (IsPlaying) elapsed += Time.deltaTime;
            if (Keyboard.current == null) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (IsPlaying) ChangeState(State.Paused);
                else if (state == State.Paused) ChangeState(State.Playing);
            }
            if ((IsPlaying || state == State.Failed) && Keyboard.current.rKey.wasPressedThisFrame) StartLevel(Level);
        }
        void ChangeState(State next)
        {
            state = next;
            Time.timeScale = next == State.Playing ? 1 : 0;
            Cursor.lockState = next == State.Playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = next != State.Playing;
        }
        public void StartLevel(int level)
        {
            if (World != null) { World.SetActive(false); Destroy(World); }
            Level = level;
            elapsed = 0;
            enemies = 0;
            ChangeState(State.Playing);
            menuCamera.gameObject.SetActive(false);
            World = new GameObject("Arena " + (level + 1));
            Box("Floor", new Vector3(0, -.5f, 10), new Vector3(26, 1, 36), floorMaterial);
            Box("Back wall", new Vector3(0, 2, -8), new Vector3(26, 4, 1), wallMaterial);
            Box("Far wall", new Vector3(0, 2, 28), new Vector3(26, 4, 1), wallMaterial);
            Box("Left wall", new Vector3(-13, 2, 10), new Vector3(1, 4, 36), wallMaterial);
            Box("Right wall", new Vector3(13, 2, 10), new Vector3(1, 4, 36), wallMaterial);
            for (int z = -5; z < 28; z += 4) Box("Floor stripe", new Vector3(0, .005f, z), new Vector3(25, .01f, .045f), accentMaterial, false);
            Box("Cover A", new Vector3(-4, 1.2f, 7), new Vector3(4, 2.4f, 2), wallMaterial);
            Box("Cover B", new Vector3(4, 1.2f, 15), new Vector3(4, 2.4f, 2), wallMaterial);
            if (level >= 1) Box("Center cover", new Vector3(1, 1.2f, 4), new Vector3(2, 2.4f, 3), wallMaterial);
            if (level >= 2) Box("Divider", new Vector3(-3, 1.5f, 20), new Vector3(1, 3, 9), wallMaterial);
            if (level >= 3) Box("Right barricade", new Vector3(8, 1.5f, 11), new Vector3(5, 3, 1), wallMaterial);
            Player = new GameObject("Player").AddComponent<PlayerController>();
            Player.transform.SetParent(World.transform);
            Player.transform.position = new Vector3(0, .1f, -4);
            Player.Initialize();
            Spawn(new Vector3(-8, 0, 10), 0);
            Spawn(new Vector3(5, 0, 10), level >= 1 ? 1 : 0);
            Spawn(new Vector3(0, 0, 23), level >= 2 ? 2 : 0);
            if (level >= 1) Spawn(new Vector3(9, 0, 21), 0);
            if (level >= 2) Spawn(new Vector3(-9, 0, 24), 3);
            if (level >= 3) { Spawn(new Vector3(-9, 0, 4), 1); Spawn(new Vector3(9, 0, 6), 3); Spawn(new Vector3(5, 0, 26), 2); }
        }
        void Box(string name, Vector3 position, Vector3 scale, Material material, bool solid = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.layer = 8;
            box.transform.SetParent(World.transform);
            box.transform.position = position;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Destroy(box.GetComponent<Collider>());
        }
        void Spawn(Vector3 position, int kind)
        {
            var enemy = new GameObject(new[] { "Grunt", "Shotgunner", "Sniper", "Turret" }[kind]);
            enemy.transform.SetParent(World.transform);
            enemy.transform.position = position;
            var body = GameObject.CreatePrimitive(kind == 3 ? PrimitiveType.Cube : PrimitiveType.Capsule);
            body.transform.SetParent(enemy.transform, false);
            body.transform.localPosition = Vector3.up;
            body.transform.localScale = kind == 3 ? new Vector3(1.2f, 1.4f, 1.2f) : new Vector3(.8f, 1, .8f);
            body.GetComponent<Renderer>().sharedMaterial = enemyMaterials[kind];
            enemy.AddComponent<EnemyController>().Initialize(kind);
            enemies++;
        }
        public void Fail() { if (IsPlaying) ChangeState(State.Failed); }
        public void EnemyKilled()
        {
            enemies--;
            if (enemies > 0) return;
            float best = PlayerPrefs.GetFloat("Blinkstrike.Best." + Level, float.MaxValue);
            if (elapsed < best) PlayerPrefs.SetFloat("Blinkstrike.Best." + Level, elapsed);
            unlocked = Mathf.Max(unlocked, Mathf.Min(3, Level + 1));
            PlayerPrefs.SetInt("Blinkstrike.Unlocked", unlocked);
            PlayerPrefs.Save();
            ChangeState(State.Complete);
        }
        public void Tracer(Vector3 from, Vector3 to, Color color)
        {
            audioSource.PlayOneShot(shotSound);
            var line = new GameObject("Shot trail").AddComponent<LineRenderer>();
            line.transform.SetParent(World.transform);
            line.sharedMaterial = EffectMaterial;
            line.startColor = line.endColor = color;
            line.startWidth = .035f;
            line.endWidth = .01f;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            Destroy(line.gameObject, .07f);
        }
        string Medal() => elapsed <= targets[Level] ? "DIAMOND" : elapsed <= targets[Level] * 1.5f ? "GOLD" : elapsed <= targets[Level] * 2.5f ? "SILVER" : "BRONZE";
        void MainMenu()
        {
            if (World != null) { World.SetActive(false); Destroy(World); }
            menuCamera.gameObject.SetActive(true);
            ChangeState(State.Menu);
        }
        void OnGUI()
        {
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) * .5f, (Screen.height - 720 * scale) * .5f, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 52, fontStyle = FontStyle.Bold };
                title.normal.textColor = Color.cyan;
                subtitle = new GUIStyle(GUI.skin.label) { fontSize = 25 };
                label = new GUIStyle(GUI.skin.label) { fontSize = 18 };
                button = new GUIStyle(GUI.skin.button) { fontSize = 21 };
            }
            if (IsPlaying)
            {
                GUI.Label(new Rect(30, 25, 600, 40), names[Level], subtitle);
                GUI.Label(new Rect(30, 70, 500, 30), $"{elapsed:0.00}s    /    {enemies} TARGETS LEFT", label);
                GUI.Label(new Rect(620, 338, 40, 40), "+", subtitle);
                GUI.Label(new Rect(30, 650, 1200, 40), "WASD Move   /   Mouse Aim   /   LMB Shoot   /   Space Jump   /   R Retry   /   Esc Pause", label);
                GUI.Label(new Rect(30, 610, 1200, 35), Level == 0 ? "ONE HIT = RESTART. Use cover and dodge the red projectiles." : $"SHIFT Dash: {(Player.DashRemaining > 0 ? Player.DashRemaining.ToString("0.0") + "s" : "READY")}   " + (Level >= 2 ? "/   Hold RMB + shoot to teleport on kill" : ""), label);
                return;
            }
            GUI.Box(new Rect(230, 65, 820, 590), GUIContent.none);
            GUI.Label(new Rect(280, 95, 730, 75), "BLINKSTRIKE", title);
            if (state == State.Menu)
            {
                GUI.Label(new Rect(280, 170, 730, 45), "Clear the room. Don't get shot. Beat the clock.", label);
                for (int i = 0; i < 4; i++)
                {
                    GUI.enabled = i <= unlocked;
                    float best = PlayerPrefs.GetFloat("Blinkstrike.Best." + i, 0);
                    if (GUI.Button(new Rect(280, 230 + i * 65, 720, 52), names[i] + (i > unlocked ? "  /  LOCKED" : best > 0 ? $"  /  BEST {best:0.00}s" : ""), button)) StartLevel(i);
                }
                GUI.enabled = true;
                if (GUI.Button(new Rect(280, 510, 350, 52), "SETTINGS", button)) ChangeState(State.Settings);
                if (GUI.Button(new Rect(650, 510, 350, 52), "QUIT", button)) Application.Quit();
            }
            else if (state == State.Settings)
            {
                GUI.Label(new Rect(280, 230, 700, 40), $"Mouse sensitivity: {Sensitivity:0.0}", subtitle);
                Sensitivity = GUI.HorizontalSlider(new Rect(280, 290, 700, 30), Sensitivity, .3f, 4);
                GUI.Label(new Rect(280, 340, 700, 40), $"Volume: {volume:P0}", subtitle);
                volume = GUI.HorizontalSlider(new Rect(280, 400, 700, 30), volume, 0, 1);
                AudioListener.volume = volume;
                if (GUI.Button(new Rect(280, 510, 720, 52), "SAVE & BACK", button))
                {
                    PlayerPrefs.SetFloat("Blinkstrike.Sensitivity", Sensitivity);
                    PlayerPrefs.SetFloat("Blinkstrike.Volume", volume);
                    PlayerPrefs.Save();
                    ChangeState(State.Menu);
                }
            }
            else
            {
                string headline = state == State.Paused ? "PAUSED" : state == State.Failed ? "ATTEMPT FAILED" : $"{Medal()}  /  {elapsed:0.00}s";
                GUI.Label(new Rect(280, 230, 730, 55), headline, subtitle);
                GUI.Label(new Rect(280, 290, 730, 45), state == State.Complete ? "Room cleared. Your best time is saved." : "Every shot counts. Every hit is fatal.", label);
                if (GUI.Button(new Rect(280, 365, 720, 55), state == State.Paused ? "RESUME" : "RETRY", button))
                { if (state == State.Paused) ChangeState(State.Playing); else StartLevel(Level); }
                if (state == State.Complete && Level < 3 && GUI.Button(new Rect(280, 435, 720, 55), "NEXT LEVEL", button)) StartLevel(Level + 1);
                if (GUI.Button(new Rect(280, 520, 720, 55), "MAIN MENU", button)) MainMenu();
            }
        }
        void OnDestroy() { Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }
}
