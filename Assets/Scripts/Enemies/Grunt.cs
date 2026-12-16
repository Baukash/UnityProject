using UnityEngine;
using UnityEngine.AI;
namespace Blinkstrike
{
    public enum EnemyKind { Grunt, Shotgunner, Sniper, Turret }
    [RequireComponent(typeof(Health))]
    public class Grunt : MonoBehaviour
    {
        public EnemyKind Kind;
        [SerializeField] Material _laserMaterial;
        public Health Health { get; private set; }
        PlayerController player;
        NavMeshAgent agent;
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
            Color color = Kind == EnemyKind.Grunt ? Color.red :
                Kind == EnemyKind.Shotgunner ? Color.yellow :
                Kind == EnemyKind.Sniper ? new Color(.65f, .1f, 1f) : new Color(0f, .35f, 1f);
            Transform body = transform.Find("Body");
            if (body != null)
            {
                foreach (var renderer in body.GetComponentsInChildren<Renderer>())
                {
                    var properties = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(properties);
                    properties.SetColor("_BaseColor", color);
                    properties.SetColor("_Color", color);
                    renderer.SetPropertyBlock(properties);
                }
            }
            player = FindAnyObjectByType<PlayerController>();
            laser = gameObject.AddComponent<LineRenderer>();
            laser.positionCount = 2;
            laser.sharedMaterial = _laserMaterial;
            laser.startColor = laser.endColor = Color.red;
            laser.startWidth = laser.endWidth = .045f;
            laser.enabled = false;
            if (Kind == EnemyKind.Grunt || Kind == EnemyKind.Shotgunner)
            {
                agent = gameObject.AddComponent<NavMeshAgent>();
                agent.radius = .4f; agent.height = 1.8f; agent.speed = Kind == EnemyKind.Shotgunner ? 2.4f : 3.2f;
                agent.angularSpeed = 360; agent.acceleration = 16;
                if (NavMesh.SamplePosition(transform.position, out var hit, 3, NavMesh.AllAreas)) agent.Warp(hit.position);
            }
            Health.Died += Die;
            cooldown = 1;
        }
        void Die(Health health)
        {
            if (agent != null) agent.enabled = false;
            laser.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            transform.Rotate(-90, 0, 0);
            Destroy(gameObject, 1.5f);
        }
        void Update()
        {
            if (GameManager.Paused) return;
            if (Health.IsDead || player == null) return;
            if (!GameManager.IsPlaying) { laser.enabled = false; if (agent != null && agent.isOnNavMesh) agent.isStopped = true; return; }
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
                    EnemyBullet.Spawn(eye, direction * (pellets > 1 ? 22 : 15), transform, _laserMaterial,
                        player.CameraTransform, pellets > 1);
                }
                cooldown = Kind == EnemyKind.Turret ? .38f : Kind == EnemyKind.Shotgunner ? 1.5f : .85f;
            }
            ProceduralSfx.Play(ProceduralSfx.EnemyShot, eye, .7f);
        }
    }
    public class EnemyBullet : MonoBehaviour
    {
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

        float life;
        public static void Spawn(Vector3 point, Vector3 speed, Transform source, Material material,
            Transform viewer, bool pellet)
        {
            var go = new GameObject("Enemy projectile");
            go.transform.position = point;
            var b = go.AddComponent<EnemyBullet>(); b.velocity = speed; b.owner = source;
            b.viewer = viewer;
            float diameter = pellet ? .14f : .23f;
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
            tint.SetColor("_BaseColor", new Color(2f, 1.8f, .72f));
            mesh.SetPropertyBlock(tint);

            var rim = new GameObject("Orange rim").AddComponent<LineRenderer>();
            rim.transform.SetParent(go.transform, false);
            rim.transform.localScale = Vector3.one * diameter;
            rim.sharedMaterial = material;
            rim.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rim.useWorldSpace = false;
            rim.loop = true;
            rim.positionCount = Ring.Length;
            rim.SetPositions(Ring);
            rim.startWidth = rim.endWidth = diameter * .19f;
            tint.SetColor("_BaseColor", new Color(1f, .32f, .035f));
            rim.SetPropertyBlock(tint);

            b.trail = go.AddComponent<LineRenderer>();
            b.trail.sharedMaterial = material;
            b.trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            b.trail.positionCount = 2;
            b.trail.startWidth = diameter * .65f;
            b.trail.endWidth = .012f;
            b.tailOffset = speed.normalized * (pellet ? .4f : .72f);
            b.UpdateVisual();
        }

        void UpdateVisual()
        {
            Vector3 point = transform.position;
            if (viewer && (viewer.position - point).sqrMagnitude > .0001f)
                transform.LookAt(viewer);
            trail.SetPosition(0, point);
            trail.SetPosition(1, point - tailOffset);
        }
        void Update()
        {
            if (GameManager.Paused) return;
            if (!GameManager.IsPlaying) { Destroy(gameObject); return; }
            Vector3 step = velocity * Time.deltaTime;
            if (RayUtil.Cast(transform.position, step.normalized, step.magnitude, owner, out var hit))
            {
                var player = hit.collider.GetComponentInParent<PlayerController>();
                if (player != null) player.Health.TakeDamage(1);
                Destroy(gameObject); return;
            }
            transform.position += step;
            UpdateVisual();
            life += Time.deltaTime; if (life > 5) Destroy(gameObject);
        }
    }
}
