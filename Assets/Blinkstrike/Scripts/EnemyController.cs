using UnityEngine;

namespace Blinkstrike
{
    public sealed class EnemyController : MonoBehaviour
    {
        public int Kind;
        float fireAt;
        Vector3 origin;
        LineRenderer laser;
        bool dead;
        public void Initialize(int kind)
        {
            Kind = kind;
            origin = transform.position;
            fireAt = Time.time + 1.8f + Random.value;
            if (kind == 2)
            {
                laser = gameObject.AddComponent<LineRenderer>();
                laser.sharedMaterial = GameController.Instance.EffectMaterial;
                laser.positionCount = 2;
                laser.startWidth = laser.endWidth = .025f;
                laser.startColor = laser.endColor = Color.red;
            }
        }
        void Update()
        {
            var game = GameController.Instance;
            if (dead || !game.IsPlaying) return;
            Vector3 eye = transform.position + Vector3.up * 1.2f;
            Vector3 target = game.Player.transform.position + Vector3.up * 1.1f;
            Vector3 difference = target - eye;
            bool visible = Physics.Raycast(eye, difference.normalized, out RaycastHit hit, 60) && hit.collider.GetComponent<PlayerController>() != null;
            if (laser != null)
            {
                laser.enabled = visible;
                laser.SetPosition(0, eye);
                laser.SetPosition(1, visible ? target : eye);
            }
            if (game.Level >= 3 && Kind == 0)
            {
                Vector3 next = origin + Vector3.right * Mathf.Sin(Time.time * 1.3f) * 1.3f;
                if (!Physics.CheckSphere(next + Vector3.up, .45f, 1 << 8)) transform.position = next;
            }
            if (!visible || Time.time < fireAt) return;
            if (Kind == 1 && difference.magnitude > 15) return;
            fireAt = Time.time + (Kind == 2 ? 2.4f : Kind == 1 ? 1.8f : 1.3f);
            int count = Kind == 1 ? 5 : 1;
            for (int i = 0; i < count; i++)
            {
                Vector3 direction = Quaternion.Euler(0, (i - (count - 1) * .5f) * 6, 0) * difference.normalized;
                var bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bullet.name = "Enemy projectile";
                bullet.transform.SetParent(game.World.transform);
                bullet.transform.position = eye + direction * .65f;
                bullet.transform.localScale = Vector3.one * .18f;
                Destroy(bullet.GetComponent<Collider>());
                bullet.GetComponent<Renderer>().sharedMaterial = game.ProjectileMaterial;
                bullet.AddComponent<EnemyProjectile>().Velocity = direction * (Kind == 2 ? 30 : 15);
            }
        }
        public void Kill()
        {
            if (dead) return;
            dead = true;
            gameObject.SetActive(false);
            GameController.Instance.EnemyKilled();
            Destroy(gameObject);
        }
    }
    public sealed class EnemyProjectile : MonoBehaviour
    {
        public Vector3 Velocity;
        float age;
        void Update()
        {
            if (!GameController.Instance.IsPlaying) return;
            Vector3 step = Velocity * Time.deltaTime;
            if (Physics.SphereCast(transform.position, .09f, step.normalized, out RaycastHit hit, step.magnitude))
            {
                if (hit.collider.GetComponent<PlayerController>() != null) GameController.Instance.Fail();
                Destroy(gameObject);
                return;
            }
            transform.position += step;
            age += Time.deltaTime;
            if (age > 6) Destroy(gameObject);
        }
    }
}
