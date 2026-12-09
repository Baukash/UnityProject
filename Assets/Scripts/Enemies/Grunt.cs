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
            if (Kind == EnemyKind.Grunt)
            {
                agent = gameObject.AddComponent<NavMeshAgent>();
                agent.radius = .4f; agent.height = 1.8f; agent.speed = 3.2f;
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
            if (Health.IsDead || player == null) return;
            if (!GameManager.IsPlaying) { laser.enabled = false; if (agent != null && agent.isOnNavMesh) agent.isStopped = true; return; }
            Vector3 eye = transform.position + Vector3.up * 1.5f;
            Vector3 delta = player.HeadPosition - eye;
            float range = Kind == EnemyKind.Sniper ? 35 : Kind == EnemyKind.Shotgunner ? 7 : 19;
            bool visible = delta.magnitude <= range && RayUtil.Cast(eye, delta.normalized, delta.magnitude + .3f, transform, out var hit) && hit.collider.GetComponentInParent<PlayerController>() != null;
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = visible && delta.magnitude < 11;
                agent.stoppingDistance = visible ? 8 : .5f;
                agent.SetDestination(player.transform.position);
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
                    EnemyBullet.Spawn(eye, direction * (pellets > 1 ? 22 : 15), transform, _laserMaterial);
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
        float life;
        public static void Spawn(Vector3 point, Vector3 speed, Transform source, Material material)
        {
            var go = new GameObject("Enemy projectile");
            go.transform.position = point;
            var b = go.AddComponent<EnemyBullet>(); b.velocity = speed; b.owner = source;
            var trail = go.AddComponent<LineRenderer>(); trail.sharedMaterial = material;
            trail.positionCount = 2; trail.startWidth = trail.endWidth = .1f;
            trail.SetPosition(0, point); trail.SetPosition(1, point - speed.normalized * .45f);
        }
        void Update()
        {
            if (!GameManager.IsPlaying) { Destroy(gameObject); return; }
            Vector3 step = velocity * Time.deltaTime;
            if (RayUtil.Cast(transform.position, step.normalized, step.magnitude, owner, out var hit))
            {
                var player = hit.collider.GetComponentInParent<PlayerController>();
                if (player != null) player.Health.TakeDamage(1);
                Destroy(gameObject); return;
            }
            transform.position += step;
            var line = GetComponent<LineRenderer>();
            line.SetPosition(0, transform.position); line.SetPosition(1, transform.position - velocity.normalized * .45f);
            life += Time.deltaTime; if (life > 5) Destroy(gameObject);
        }
    }
}



