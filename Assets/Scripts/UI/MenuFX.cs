using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Blinkstrike
{
    public class ButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private Vector3 _target = Vector3.one;

        private bool Active()
        {
            var b = GetComponent<Button>();
            return b == null || b.interactable;
        }

        private static void Sfx(AudioClip clip, float volume)
        {
            var cam = Camera.main;
            ProceduralSfx.Play(clip, cam != null ? cam.transform.position : Vector3.zero, volume);
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (!Active()) return;
            _target = Vector3.one * 1.06f;
            Sfx(ProceduralSfx.Beep, .2f);
        }

        public void OnPointerExit(PointerEventData e) => _target = Vector3.one;

        public void OnPointerClick(PointerEventData e)
        {
            if (Active()) Sfx(ProceduralSfx.Hit, .6f);
        }

        private void OnDisable()
        {
            _target = Vector3.one;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _target,
                1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        }
    }

    public class UiPulse : MonoBehaviour
    {
        public float Speed = 1.6f;
        public float Scale = .03f;
        private Text _text;
        private Color _base;

        private void Awake()
        {
            _text = GetComponent<Text>();
            if (_text != null) _base = _text.color;
        }

        private void Update()
        {
            float s = (Mathf.Sin(Time.unscaledTime * Speed) + 1f) * .5f;
            if (_text != null)
            {
                float k = Mathf.Lerp(.75f, 1.15f, s);
                _text.color = new Color(_base.r * k, _base.g * k, _base.b * k, _base.a);
            }
            transform.localScale = Vector3.one * (1f + Scale * s);
        }
    }

    public class ScreenFader : MonoBehaviour
    {
        private static ScreenFader _i;
        private CanvasGroup _group;
        private Coroutine _run;
        private bool _busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot() => Get();

        private static ScreenFader Get()
        {
            if (_i != null) return _i;
            var go = new GameObject("ScreenFader");
            DontDestroyOnLoad(go);
            _i = go.AddComponent<ScreenFader>();
            _i.Build();
            return _i;
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 1f;
            _group.blocksRaycasts = false;

            var img = new GameObject("Black", typeof(RectTransform), typeof(Image));
            img.transform.SetParent(transform, false);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var image = img.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;

            SceneManager.sceneLoaded += (s, m) => StartFadeIn();
            StartFadeIn();
        }

        public static void Run(Action action)
        {
            var f = Get();
            if (f._busy) return;
            f._busy = true;
            if (f._run != null) f.StopCoroutine(f._run);
            f._run = f.StartCoroutine(f.FadeOutThen(action));
        }

        private void StartFadeIn()
        {
            if (_run != null) StopCoroutine(_run);
            _run = StartCoroutine(FadeIn());
        }

        private IEnumerator FadeOutThen(Action action)
        {
            _group.blocksRaycasts = true;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / .35f)
            {
                _group.alpha = t;
                yield return null;
            }
            _group.alpha = 1f;
            action?.Invoke();
            // страховка: если сцена не сменилась, не оставляем чёрный экран
            yield return new WaitForSecondsRealtime(1.5f);
            if (_busy) StartFadeIn();
        }

        private IEnumerator FadeIn()
        {
            _group.alpha = 1f;
            yield return new WaitForSecondsRealtime(.05f);
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / .5f)
            {
                _group.alpha = 1f - t;
                yield return null;
            }
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _busy = false;
        }
    }
}