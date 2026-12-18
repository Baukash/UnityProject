using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Blinkstrike
{
    public class MenuBackdrop : MonoBehaviour
    {
        [SerializeField] private GameObject _robotPrefab;                 // Robot_Soldier_Red
        [SerializeField] private RuntimeAnimatorController _controller;   // RobotEnemy
        [SerializeField] private Material _bodyMaterial;                  // M_Enemy
        [SerializeField] private Material _gunMaterial;                   // M_EnemyGun
        [SerializeField] private Material _floorMaterial;                 // M_Floor
        [SerializeField] private VolumeProfile _profile;                  // PostFX
        [SerializeField] private Color _robotColor = new Color(.91f, .2f, .17f);

        [Header("Camera")]
        [SerializeField] private float _distance = 5.2f;
        [SerializeField] private float _height = 1.3f;
        [SerializeField] private float _lookHeight = 1.0f;
        [SerializeField, Range(0f, 0.9f)] private float _sideFraction = 0.55f; 
        [SerializeField] private float _swayAngle = 18f;
        [SerializeField] private float _swaySpeed = .25f;

        private Camera _cam;

        private void Start()
        {
            _cam = Camera.main;
            if (_cam == null) return;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.1f, .13f, .26f);

            SpawnRobot();
            SpawnLights();
            SpawnFloor();

            if (_profile != null)
            {
                var v = new GameObject("MenuVolume").AddComponent<Volume>();
                v.isGlobal = true;
                v.sharedProfile = _profile;
            }
            _cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        private void SpawnRobot()
        {
            if (_robotPrefab == null) return;
            var robot = Instantiate(_robotPrefab, Vector3.zero, Quaternion.Euler(0f, 150f, 0f));

            var anim = robot.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                if (_controller != null) anim.runtimeAnimatorController = _controller;
                anim.applyRootMotion = false;
                anim.Play("Run_Aim", 0, .25f);   // красивая поза с винтовкой
                anim.Update(0f);
                anim.speed = 0f;
            }

            foreach (var r in robot.GetComponentsInChildren<Renderer>())
            {
                bool gun = r.name.Contains("Rifle");
                var m = gun ? _gunMaterial : _bodyMaterial;
                if (m != null) r.sharedMaterial = m;
                if (gun) continue;
                var p = new MaterialPropertyBlock();
                r.GetPropertyBlock(p);
                p.SetColor("_BaseColor", _robotColor);
                p.SetColor("_EmissionColor", _robotColor * .35f);
                r.SetPropertyBlock(p);
            }
        }

        private void SpawnLights()
        {
            var key = new GameObject("Key Light").AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(.6f, .75f, 1f);
            key.intensity = 1.1f;
            key.transform.rotation = Quaternion.Euler(35f, -30f, 0f);

            var rim = new GameObject("Rim Light").AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(1f, .25f, .25f);
            rim.intensity = 8f;
            rim.range = 9f;
            rim.transform.position = new Vector3(1.8f, 2.2f, 2.5f);
        }

        private void SpawnFloor()
        {
            if (_floorMaterial == null) return;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "MenuFloor";
            floor.transform.localScale = new Vector3(3f, 1f, 3f);
            Destroy(floor.GetComponent<Collider>());
            floor.GetComponent<Renderer>().sharedMaterial = _floorMaterial;
        }

        private void LateUpdate()
        {
            if (_cam == null) return;
            float a = Mathf.Sin(Time.unscaledTime * _swaySpeed) * _swayAngle;
            var center = Vector3.zero;
            _cam.transform.position = center + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, _height, -_distance);
            _cam.transform.LookAt(center + Vector3.up * _lookHeight);
            float halfWidth = _distance * Mathf.Tan(_cam.fieldOfView * .5f * Mathf.Deg2Rad) * _cam.aspect;
            _cam.transform.position -= _cam.transform.right * (halfWidth * _sideFraction);   
        }
    }
}