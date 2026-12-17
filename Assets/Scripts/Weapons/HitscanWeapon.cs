using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Blinkstrike
{
    [Serializable]
    public class WeaponSlot
    {
        public string Name = "PISTOL";
        [Tooltip("С какого уровня открыто (0 = Level 1).")]
        public int UnlockLevel;
        public int Damage = 1;
        public float Range = 120f;
        [Tooltip("Секунд между выстрелами.")]
        public float FireInterval = .45f;
        [Tooltip("Конус разброса, градусы.")]
        public float Spread;
        public int Pellets = 1;
        public float CameraKick = .9f;
        [Tooltip("Стрельба при зажатой кнопке.")]
        public bool Automatic;
        [Tooltip("Модель оружия (дочерний объект камеры). Пусто = кубик-заглушка.")]
        public Transform Model;
        public Vector3 PlaceholderScale = new Vector3(.12f, .14f, .55f);

        [NonSerialized] public Vector3 RestPosition;
        [NonSerialized] public Transform Muzzle;
        [NonSerialized] public Light Flash;
    }

    public class HitscanWeapon : MonoBehaviour
    {
        [Header("Weapons")]
        [SerializeField] private WeaponSlot[] _slots =
        {
            new WeaponSlot { Name = "PISTOL", UnlockLevel = 0, Damage = 2, Range = 120f, FireInterval = .45f,
                Spread = .15f, Pellets = 1, CameraKick = .9f },
            new WeaponSlot { Name = "SMG", UnlockLevel = 1, Damage = 1, Range = 45f, FireInterval = .08f,
                Spread = 3.5f, Pellets = 1, CameraKick = .35f, Automatic = true,
                PlaceholderScale = new Vector3(.10f, .13f, .45f) },
            new WeaponSlot { Name = "SHOTGUN", UnlockLevel = 3, Damage = 1, Range = 18f, FireInterval = 1f,
                Spread = 6f, Pellets = 8, CameraKick = 2.2f,
                PlaceholderScale = new Vector3(.14f, .14f, .75f) },
        };

        [Header("Feel")]
        [SerializeField] private float _gunKickBack = 0.06f;
        [SerializeField] private float _gunRecoverSpeed = 18f;
        [SerializeField] private float _flashDuration = 0.04f;

        [Header("Effects")]
        [SerializeField] private Material _tracerMaterial;
        [SerializeField] private Material _impactMaterial;
        [SerializeField] private float _tracerLifetime = 0.05f;

        public event Action<bool> EnemyHit;
        public string CurrentName => _slots[_current].Name;

        private PlayerController _player;
        private PlayerInputHandler _input;
        private int _current;
        private float _nextFireTime;
        private float _flashOffTime;
        private GUIStyle _label;

        private void Awake()
        {
            _player = GetComponentInParent<PlayerController>();
            _input = GetComponentInParent<PlayerInputHandler>();

            Transform oldGun = transform.Find("Gun");
            Material gunMaterial = null;
            if (oldGun != null && oldGun.TryGetComponent(out Renderer gr)) gunMaterial = gr.sharedMaterial;

            for (int i = 0; i < _slots.Length; i++)
            {
                var s = _slots[i];
                if (s.Model == null)
                    s.Model = (i == 0 && oldGun != null) ? oldGun : MakePlaceholder(s, gunMaterial);
                s.RestPosition = s.Model.localPosition;
                s.Muzzle = s.Model.Find("Muzzle");
                if (s.Muzzle != null)
                {
                    s.Flash = s.Muzzle.GetComponent<Light>();
                    if (s.Flash != null) s.Flash.enabled = false;
                }
            }
            Select(0);
        }

        private Transform MakePlaceholder(WeaponSlot s, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Gun_" + s.Name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(.25f, -.22f, .45f);
            go.transform.localScale = s.PlaceholderScale;
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(go.transform, false);
            muzzle.localPosition = new Vector3(0, 0, .6f);
            return go.transform;
        }

        private bool IsUnlocked(int i) =>
            GameProgress.UnlockAll || GameProgress.CurrentIndex() >= _slots[i].UnlockLevel;

        private void Select(int index)
        {
            _current = index;
            for (int i = 0; i < _slots.Length; i++) _slots[i].Model.gameObject.SetActive(i == index);
            _nextFireTime = Time.time + .15f;
        }

        private void Cycle(int dir)
        {
            for (int step = 1; step < _slots.Length; step++)
            {
                int i = ((_current + dir * step) % _slots.Length + _slots.Length) % _slots.Length;
                if (IsUnlocked(i)) { Select(i); return; }
            }
        }

        private void HandleSwitch()
        {
            var k = Keyboard.current;
            if (k != null)
                for (int i = 0; i < _slots.Length && i < 9; i++)
                    if (k[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame && IsUnlocked(i) && i != _current)
                    { Select(i); return; }

            var m = Mouse.current;
            if (m != null)
            {
                float wheel = m.scroll.ReadValue().y;
                if (wheel > .1f) Cycle(1);
                else if (wheel < -.1f) Cycle(-1);
            }
        }

        private void Update()
        {
            var s = _slots[_current];
            if (s.Flash != null && s.Flash.enabled && Time.time >= _flashOffTime) s.Flash.enabled = false;
            s.Model.localPosition = Vector3.Lerp(s.Model.localPosition, s.RestPosition, _gunRecoverSpeed * Time.deltaTime);

            // No shooting after death, after the level ended, or while control is disabled.
            if (GameManager.Paused || !_player.ControlEnabled || !GameManager.IsPlaying) return;

            HandleSwitch();
            s = _slots[_current];

            bool trigger = s.Automatic ? _input.FireHeld : Controls.Down(Command.Fire, true);
            if (trigger && Time.time >= _nextFireTime) Fire(s);
        }

        private void Fire(WeaponSlot s)
        {
            _nextFireTime = Time.time + s.FireInterval;

            Transform cam = _player.CameraTransform;
            Vector3 origin = cam.position;
            Vector3 muzzlePosition = s.Muzzle != null ? s.Muzzle.position : origin + cam.forward * .5f;

            for (int p = 0; p < s.Pellets; p++)
            {
                Vector3 direction = cam.forward;
                if (s.Spread > 0f)
                    direction = cam.rotation * Quaternion.Euler(
                        UnityEngine.Random.Range(-s.Spread, s.Spread),
                        UnityEngine.Random.Range(-s.Spread, s.Spread), 0) * Vector3.forward;

                Vector3 endPoint = origin + direction * s.Range;
                if (RayUtil.Cast(origin, direction, s.Range, _player.transform, out RaycastHit hit))
                {
                    endPoint = hit.point;
                    Health target = hit.collider.GetComponentInParent<Health>();
                    if (target != null && !target.IsDead)
                    {
                        target.TakeDamage(s.Damage);
                        bool killed = target.IsDead;
                        ProceduralSfx.Play(killed ? ProceduralSfx.Kill : ProceduralSfx.Hit, hit.point, 0.9f);
                        EnemyHit?.Invoke(killed);
                    }
                    SpawnImpact(hit.point, hit.normal);
                }
                SpawnTracer(muzzlePosition, endPoint);
            }

            _player.AddRecoil(s.CameraKick);
            s.Model.localPosition = s.RestPosition + Vector3.back * _gunKickBack;
            if (s.Flash != null) { s.Flash.enabled = true; _flashOffTime = Time.time + _flashDuration; }
            ProceduralSfx.Play(ProceduralSfx.Shot, origin, 0.5f);
        }

        private void SpawnTracer(Vector3 from, Vector3 to)
        {
            var go = new GameObject("Tracer");
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.startWidth = 0.03f;
            line.endWidth = 0.03f;
            line.sharedMaterial = _tracerMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            Destroy(go, _tracerLifetime);
        }

        private void SpawnImpact(Vector3 point, Vector3 normal)
        {
            GameObject fx = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fx.GetComponent<Collider>().enabled = false;
            fx.transform.position = point + normal * 0.02f;
            fx.transform.localScale = Vector3.one * 0.15f;

            var rend = fx.GetComponent<Renderer>();
            rend.sharedMaterial = _impactMaterial;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Destroy(fx, 0.12f);
        }

        private void OnGUI()
        {
            if (GameManager.Paused || !GameManager.IsPlaying) return;
            if (_label == null)
                _label = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            for (int i = 0; i < _slots.Length; i++)
            {
                bool open = IsUnlocked(i);
                _label.normal.textColor = i == _current ? new Color(.45f, .8f, 1f)
                    : open ? new Color(1, 1, 1, .6f) : new Color(1, 1, 1, .25f);
                string text = (i + 1) + "  " + _slots[i].Name + (open ? "" : "  (locked)");
                GUI.Label(new Rect(Screen.width - 260, Screen.height - 110 + i * 26, 240, 26), text, _label);
            }
        }
    }
}