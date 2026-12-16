using System;
using UnityEngine;

namespace Blinkstrike
{
    public static class ProceduralSfx
    {
        private const int SampleRate = 44100;

        private static AudioClip _shot, _hit, _kill, _beep, _enemyShot, _playerDeath;

        private static AudioClip wind, skid, blink, landing;
        public static AudioClip Blink => Get(ref blink, "blink", .35f,
            t => (.34f * Mathf.Sin(6.283f * (170 + 1350*t)*t) + Noise() * .13f)
                * Mathf.Sin(Mathf.PI*t/.35f) * Mathf.Exp(-5*t));
        public static AudioClip Landing => Get(ref landing, "landing", .18f,
            t => (.48f * Mathf.Sin(6.283f * (108 - 230*t)*t) + Noise() * .12f) * Mathf.Exp(-23*t));
        public static AudioClip Wind => Get(ref wind, "dash wind", .32f,
            t => (Noise() * .32f + .23f * Mathf.Sin(6.283f * (280 - 380*t)*t)) * Mathf.Sin(Mathf.PI*t/.32f) * Mathf.Exp(-4*t));
        public static AudioClip Skid => Get(ref skid, "slide friction", .62f,
            t => Noise() * (.16f + .06f * Mathf.Sin(93*t)) * Mathf.Sin(Mathf.PI*t/.62f));

        public static AudioClip Shot => Get(ref _shot, "sfx_shot", 0.14f,
            t => (Noise() * 0.6f + Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.5f) * Mathf.Exp(-t * 35f));

        public static AudioClip Hit => Get(ref _hit, "sfx_hit", 0.08f,
            t => Mathf.Sin(2f * Mathf.PI * 1000f * t) * Mathf.Exp(-t * 40f) * 0.5f);

        public static AudioClip Kill => Get(ref _kill, "sfx_kill", 0.16f,
            t => (Mathf.Sin(2f * Mathf.PI * 400f * t) + Mathf.Sin(2f * Mathf.PI * 600f * t)) * Mathf.Exp(-t * 18f) * 0.35f);

        public static AudioClip Beep => Get(ref _beep, "sfx_beep", 0.15f,
            t => Mathf.Sin(2f * Mathf.PI * 700f * t) * Mathf.Exp(-t * 12f) * 0.4f);

        public static AudioClip EnemyShot => Get(ref _enemyShot, "sfx_enemy_shot", 0.2f,
            t => (Noise() * 0.7f + Mathf.Sin(2f * Mathf.PI * 90f * t) * 0.5f) * Mathf.Exp(-t * 25f));

        public static AudioClip PlayerDeath => Get(ref _playerDeath, "sfx_player_death", 0.6f,
            t => Mathf.Sin(2f * Mathf.PI * (140f - 160f * t) * t) * Mathf.Exp(-t * 4f) * 0.6f);

        public static void Play(AudioClip clip, Vector3 position, float volume = 1f)
        {
            if (clip != null) AudioSource.PlayClipAtPoint(clip, position, volume);
        }

        private static float Noise() => UnityEngine.Random.value * 2f - 1f;

        private static AudioClip Get(ref AudioClip cache, string name, float length, Func<float, float> sample)
        {
            if (cache != null) return cache;

            int count = Mathf.CeilToInt(length * SampleRate);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                data[i] = Mathf.Clamp(sample(i / (float)SampleRate), -1f, 1f);
            }

            cache = AudioClip.Create(name, count, 1, SampleRate, false);
            cache.SetData(data, 0);
            return cache;
        }
    }
}
