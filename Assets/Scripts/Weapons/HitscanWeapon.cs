using System;
using UnityEngine;

namespace Blinkstrike
{
    public class HitscanWeapon : MonoBehaviour
    {
        [Header("Stats")]
        [SerializeField] private int _damage = 1;
        [SerializeField] private float _range = 120f;
        [Tooltip("Seconds between shots (cooldown).")]
        [SerializeField] private float _fireInterval = 1f;

        [Header("Feel")]
        [SerializeField] private float _cameraKick = 0.9f;
        [SerializeField] private float _gunKickBack = 0.06f;
        [SerializeField] private float _gunRecoverSpeed = 18f;
        [SerializeField] private float _flashDuration = 0.04f;

        [Header("Effects")]
        [SerializeField] private Material _tracerMaterial;
        [SerializeField] private Material _impactMaterial;
        [SerializeField] private float _tracerLifetime = 0.05f;

        public event Action<bool> EnemyHit;

        private PlayerController _player;
        private PlayerInputHandler _input;
        private Transform _gun;
        private Transform _muzzle;
        private Light _flash;
        private Vector3 _gunRestPosition;
        private float _nextFireTime;
        private float _flashOffTime;

        private void Awake()
        {
            _player = GetComponentInParent<PlayerController>();
            _input = GetComponentInParent<PlayerInputHandler>();

            _gun = transform.Find("Gun");
            if (_gun != null)
            {
                _gunRestPosition = _gun.localPosition;
                _muzzle = _gun.Find("Muzzle");
                if (_muzzle != null)
                {
                    _flash = _muzzle.GetComponent<Light>();
                    if (_flash != null) _flash.enabled = false;
                }
            }
        }

        private void Update()
        {
            if (_flash != null && _flash.enabled && Time.time >= _flashOffTime) _flash.enabled = false;

            if (_gun != null)
            {
                _gun.localPosition = Vector3.Lerp(_gun.localPosition, _gunRestPosition, _gunRecoverSpeed * Time.deltaTime);
            }

            // No shooting after death, after the level ended, or while control is disabled.
            if (GameManager.Paused || !_player.ControlEnabled || !GameManager.IsPlaying) return;

            if (_input.FireHeld && Time.time >= _nextFireTime) Fire();
        }

        private void Fire()
        {
            _nextFireTime = Time.time + _fireInterval;

            Transform cam = _player.CameraTransform;
            Vector3 origin = cam.position;
            Vector3 direction = cam.forward;
            Vector3 endPoint = origin + direction * _range;

            if (RayUtil.Cast(origin, direction, _range, _player.transform, out RaycastHit hit))
            {
                endPoint = hit.point;

                Health target = hit.collider.GetComponentInParent<Health>();
                if (target != null && !target.IsDead)
                {
                    target.TakeDamage(_damage);
                    bool killed = target.IsDead;
                    ProceduralSfx.Play(killed ? ProceduralSfx.Kill : ProceduralSfx.Hit, hit.point, 0.9f);
                    EnemyHit?.Invoke(killed);
                }

                SpawnImpact(hit.point, hit.normal);
            }

            Vector3 muzzlePosition = _muzzle != null ? _muzzle.position : origin + direction * 0.5f;
            SpawnTracer(muzzlePosition, endPoint);

            _player.AddRecoil(_cameraKick);
            if (_gun != null) _gun.localPosition = _gunRestPosition + Vector3.back * _gunKickBack;
            if (_flash != null)
            {
                _flash.enabled = true;
                _flashOffTime = Time.time + _flashDuration;
            }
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
    }
}
