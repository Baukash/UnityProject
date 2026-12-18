using UnityEngine;
using UnityEngine.AI;
using System.Collections;

namespace Blinkstrike
{
    public enum EnemyKind { Grunt, Shotgunner, Sniper, Turret }
    [RequireComponent(typeof(Health))]
    public class Grunt : MonoBehaviour
    {
        public EnemyKind Kind;
        [Tooltip("Не ходит: стоит на месте и стреляет, если видит игрока")]
        public bool Stationary;
        [SerializeField] Material _laserMaterial;
        public Health Health { get; private set; }
        PlayerController player;
        NavMeshAgent agent;
        Animator animator;
        LineRenderer laser;
        float cooldown, charge;
        public const float SniperAimDuration = 1.6f;
        public bool IsLocking => Kind == EnemyKind.Sniper && isActiveAndEnabled && Health != null && !Health.IsDead && GameManager.IsPlaying && laser != null && laser.enabled && charge > 0;
        public float LockProgress => IsLocking ? Mathf.Clamp01(charge / SniperAimDuration) : 0;
        public float LockSecondsRemaining => Mathf.Max(0, SniperAimDuration - charge);
        public void SetPatrol(Vector3[] points) { }
        void Awake() { Health = GetComponent<Health>(); }
        void Start()
        {
            // Configure after all Awake calls, so Health initialization cannot reset this.
            Health.SetMax(Kind == EnemyKind.Grunt || Kind == EnemyKind.Sniper ? 1 : Kind == EnemyKind.Turret ? 3 : 2);
            Color color = Kind == EnemyKind.Grunt ? new Color(.91f, .2f, .17f) :
                Kind == EnemyKind.Shotgunner ? new Color(1f, .78f, .1f) :
                Kind == EnemyKind.Sniper ? new Color(.65f, .1f, 1f) : new Color(0f, .35f, 1f);
            Transform model = transform.Find("Model");
            animator = model != null ? model.GetComponent<Animator>() : null;
            var capsule = GetComponent<CapsuleCollider>();
            if (Kind == EnemyKind.Turret)
            {
                if (model != null) model.gameObject.SetActive(false);
                Transform turretModel = transform.Find("TurretModel");
                if (turretModel != null)
                {
                    turretModel.gameObject.SetActive(true);
                    Tint(turretModel, color);
                }
                else
                {
                    // запасной вариант: старая капсула
                    foreach (var n in new[] { "Body", "Gun" })
                    {
                        var t = transform.Find(n);
                        if (t != null) t.gameObject.SetActive(true);
                    }
                    Tint(transform.Find("Body"), color);
                }
                animator = null;
            }
            else if (model != null)
            {
                // все красные, различаются формой и размером
                Vector3 s = Kind == EnemyKind.Shotgunner ? new Vector3(1.3f, .95f, 1.3f)
                          : Kind == EnemyKind.Sniper ? new Vector3(.85f, 1.25f, .85f)
                          : Vector3.one;
                model.localScale = s;
                Tint(model, color);
                if (capsule != null)
                {
                    capsule.radius *= s.x;
                    capsule.height *= s.y;
                    capsule.center = new Vector3(capsule.center.x, capsule.height * .5f, capsule.center.z);
                }
            }
            player = FindAnyObjectByType<PlayerController>();
            laser = gameObject.AddComponent<LineRenderer>();
            laser.positionCount = 2;
            laser.sharedMaterial = _laserMaterial;
            laser.startColor = laser.endColor = Color.red;
            laser.startWidth = laser.endWidth = .045f;
            laser.enabled = false;
            if ((Kind == EnemyKind.Grunt || Kind == EnemyKind.Shotgunner) && !Stationary)
            {
                agent = gameObject.AddComponent<NavMeshAgent>();
                agent.radius = .4f; agent.height = 1.8f; agent.speed = Kind == EnemyKind.Shotgunner ? 2.4f : 3.2f;
                agent.angularSpeed = 360; agent.acceleration = 16;
                if (NavMesh.SamplePosition(transform.position, out var hit, 3, NavMesh.AllAreas)) agent.Warp(hit.position);
            }
            Health.Died += Die;
            cooldown = 1;
        }
        static void Tint(Transform root, Color c)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.Contains("Rifle")) continue; // винтовка остаётся тёмной
                var p = new MaterialPropertyBlock();
                r.GetPropertyBlock(p);
                p.SetColor("_BaseColor", c);
                p.SetColor("_EmissionColor", c * .35f);
                r.SetPropertyBlock(p);
            }
        }
        void Die(Health health)
        {
            if (animator != null) animator.speed = 0;
            if (agent != null) agent.enabled = false;
            laser.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            transform.Rotate(-90, 0, 0);
            Destroy(gameObject, 1.5f);
            StartCoroutine(Dissolve());
        }
        IEnumerator Dissolve()
        {
            var renderers = GetComponentsInChildren<Renderer>();
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f)
            {
                foreach (var r in renderers)
                {
                    var p = new MaterialPropertyBlock();
                    r.GetPropertyBlock(p);          
                    p.SetFloat("_Dissolve", t);
                    r.SetPropertyBlock(p);
                }
                yield return null;
            }
        }
        void Update()
        {
            if (GameManager.Paused) return;
            if (Health.IsDead || player == null) return;
            if (!GameManager.IsPlaying) { laser.enabled = false; if (agent != null && agent.isOnNavMesh) agent.isStopped = true; return; }
            if (Time.timeSinceLevelLoad < .5f) { laser.enabled = false; return; }   // grace period при старте уровня
            Vector3 eye = transform.position + Vector3.up * 1.5f;
            Vector3 delta = player.HeadPosition - eye;
            float range = Kind == EnemyKind.Sniper ? 35 : Kind == EnemyKind.Shotgunner ? 7 : 19;
            bool visible = delta.magnitude <= range && RayUtil.Cast(eye, delta.normalized, delta.magnitude + .3f, transform, out var hit) && hit.collider.GetComponentInParent<PlayerController>() != null;
            if (agent != null && agent.isOnNavMesh)
            {
                bool closeRange = Kind == EnemyKind.Shotgunner;
                agent.isStopped = closeRange
                    ? delta.sqrMagnitude > 24f * 24f || (visible && delta.magnitude < 3.5f)
                    : visible && delta.magnitude < 11;
                agent.stoppingDistance = visible ? (closeRange ? 3f : 8f) : .5f;
                if (!agent.isStopped) agent.SetDestination(player.transform.position);
            }
            if (animator != null)
                animator.speed = agent != null && agent.enabled
                    ? Mathf.Clamp01(agent.velocity.magnitude / Mathf.Max(agent.speed, .01f))
                    : 0f;
            if (visible)
            {
                var flat = new Vector3(delta.x, 0, delta.z);
                if (flat.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(flat);
            }
            cooldown -= Time.deltaTime;
            if (!visible || cooldown > 0) { charge = 0; laser.enabled = false; return; }
            if (Kind == EnemyKind.Sniper)
            {
                charge += Time.deltaTime;
                laser.enabled = true;
                laser.SetPosition(0, eye);
                laser.SetPosition(1, player.HeadPosition);
                if (charge < SniperAimDuration) return;
                // Hitscan after warning: evade by breaking sight before the warning completes.
                player.Health.TakeDamage(1);
                cooldown = 2.4f; charge = 0; laser.enabled = false;
            }
            else
            {
                int pellets = Kind == EnemyKind.Shotgunner ? 7 : 1;
                for (int i = 0; i < pellets; i++)
                {
                    Vector3 direction = Quaternion.Euler(pellets > 1 ? Random.Range(-3f, 3f) : 0, (i - (pellets - 1) * .5f) * 4, 0) * delta.normalized;
                    Projectile.Spawn(eye, direction, transform, _laserMaterial, player.CameraTransform, pellets > 1);
                }
                cooldown = Kind == EnemyKind.Turret ? .38f : Kind == EnemyKind.Shotgunner ? 1.5f : .85f;
            }
            ProceduralSfx.Play(ProceduralSfx.EnemyShot, eye, .7f);
        }
    }
    public sealed class Projectile : MonoBehaviour
    {
        const float PlayerProjectileSpeed = 30f;
        HitscanWeapon weapon;
        bool playerShot;
        float remaining, travelled;
        float damage;
        Vector3 velocity;
        Transform owner;
        Transform viewer;
        LineRenderer trail;
        Vector3 tailOffset;
        static readonly Vector3[] Ring = MakeRing();

        static Vector3[] MakeRing()
        {
            var points = new Vector3[24];
            for (int i = 0; i < points.Length; i++)
            {
                float a = i * 2f * Mathf.PI / points.Length;
                points[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * .57f;
            }
            return points;
        }

        public static void Spawn(Vector3 point, Vector3 direction, Transform source, Material material,
            Transform viewer, bool pellet, HitscanWeapon weapon = null, WeaponSlot slot = null)
        {
            bool friendly = weapon != null;
            float speed = friendly ? PlayerProjectileSpeed : (pellet ? 22f : 15f);
            var go = new GameObject(friendly ? "Player projectile" : "Enemy projectile");
            go.transform.position = point;
            var b = go.AddComponent<Projectile>();
            b.velocity = direction.normalized * speed;
            b.owner = source;
            b.playerShot = friendly;
            b.weapon = weapon;
            b.remaining = friendly ? slot.Range : speed * 5f;
            b.damage = friendly ? slot.Damage : 1;
            b.viewer = viewer;
            float diameter = friendly ? (pellet ? .045f : .085f) : (pellet ? .14f : .23f);
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "Bright core";
            // The sphere is visual only. The original ray test handles all hits.
            var collider = core.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            core.transform.SetParent(go.transform, false);
            core.transform.localScale = Vector3.one * diameter;
            var mesh = core.GetComponent<MeshRenderer>();
            mesh.sharedMaterial = material;
            mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", friendly ? new Color(.75f, 1.9f, 2f) : new Color(2f, 1.8f, .72f));
            mesh.SetPropertyBlock(tint);

            var rim = new GameObject("Projectile rim").AddComponent<LineRenderer>();
            rim.transform.SetParent(go.transform, false);
            rim.transform.localScale = Vector3.one * diameter;
            rim.sharedMaterial = material;
            rim.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rim.useWorldSpace = false;
            rim.loop = true;
            rim.positionCount = Ring.Length;
            rim.SetPositions(Ring);
            rim.startWidth = rim.endWidth = diameter * .19f;
            tint.SetColor("_BaseColor", friendly ? new Color(.05f, .75f, 1f) : new Color(1f, .32f, .035f));
            rim.SetPropertyBlock(tint);

            b.trail = go.AddComponent<LineRenderer>();
            b.trail.sharedMaterial = material;
            if (friendly) b.trail.SetPropertyBlock(tint);
            b.trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            b.trail.positionCount = 2;
            b.trail.startWidth = diameter * .65f;
            b.trail.endWidth = .012f;
            b.tailOffset = b.velocity.normalized * (pellet ? .4f : .72f);
            b.UpdateVisual();
        }

        void UpdateVisual()
        {
            Vector3 point = transform.position;
            if (viewer && (viewer.position - point).sqrMagnitude > .0001f)
                transform.LookAt(viewer);
            trail.SetPosition(0, point);
            trail.SetPosition(1, point - (playerShot ? Vector3.ClampMagnitude(tailOffset, travelled) : tailOffset));
        }
        void Update()
        {
            if (GameManager.Paused) return;
            if (!GameManager.IsPlaying) { Destroy(gameObject); return; }
            float distance = Mathf.Min(remaining, velocity.magnitude * Time.deltaTime);
            Vector3 direction = velocity.normalized;
            if (RayUtil.Cast(transform.position, direction, distance, owner, out var hit))
            {
                if (playerShot)
                {
                    if (weapon) weapon.ResolveImpact(hit, damage);
                }
                else
                {
                    var player = hit.collider.GetComponentInParent<PlayerController>();
                    if (player != null) player.Health.TakeDamage(damage);
                }
                Destroy(gameObject); return;
            }
            transform.position += direction * distance;
            travelled += distance;
            remaining -= distance;
            if (remaining <= 0f) { Destroy(gameObject); return; }
            UpdateVisual();
        }
    }
}
