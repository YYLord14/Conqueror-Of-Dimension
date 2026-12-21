using UnityEngine;

namespace ConquerorOfDimension
{
    /// <summary>
    /// Harici ses dosyası gerektirmeden kod ile yumuşak/tok buton sesi ve savaş bildirim sesi üretir.
    /// </summary>
    public class NotebookSoundFX : MonoBehaviour
    {
        private const string PrefSfxVolume = "COD_SfxVolume";
        private const string PrefSfxMuted = "COD_SfxMuted";

        private static NotebookSoundFX instance;
        private AudioSource sfxSource;
        private AudioClip clickClip;
        private AudioClip battleClip;
        private AudioClip dayPassedClip;
        private AudioClip pageTurnClip;

        public static float Volume { get; private set; } = 0.8f;
        public static bool IsMuted { get; private set; } = false;

        public static NotebookSoundFX EnsureInstance()
        {
            if (instance != null) return instance;
            GameObject go = new GameObject("NotebookSoundFX");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<NotebookSoundFX>();
            instance.Init();
            return instance;
        }

        private void Init()
        {
            Volume = PlayerPrefs.GetFloat(PrefSfxVolume, 0.8f);
            IsMuted = PlayerPrefs.GetInt(PrefSfxMuted, 0) == 1;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;

            if (FindObjectOfType<AudioListener>() == null)
            {
                gameObject.AddComponent<AudioListener>();
            }

            clickClip = CreateSoftTokClickClip();
            battleClip = CreateBattleAlertClip();
            dayPassedClip = CreateDayPassedClip();
            pageTurnClip = CreatePageTurnClip();
        }

        public static void SetVolume(float v)
        {
            EnsureInstance();
            Volume = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(PrefSfxVolume, Volume);
        }

        public static void ToggleMute()
        {
            EnsureInstance();
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt(PrefSfxMuted, IsMuted ? 1 : 0);
        }

        public static void PlayButtonClick()
        {
            NotebookSoundFX fx = EnsureInstance();
            if (fx.sfxSource == null || fx.clickClip == null || IsMuted || Volume <= 0.001f) return;
            fx.sfxSource.PlayOneShot(fx.clickClip, 0.65f * Volume);
        }

        public static void PlayBattleAlert()
        {
            NotebookSoundFX fx = EnsureInstance();
            if (fx.sfxSource == null || fx.battleClip == null || IsMuted || Volume <= 0.001f) return;
            fx.sfxSource.PlayOneShot(fx.battleClip, 0.80f * Volume);
        }

        public static void PlayDayPassed()
        {
            NotebookSoundFX fx = EnsureInstance();
            if (fx.sfxSource == null || fx.dayPassedClip == null || IsMuted || Volume <= 0.001f) return;
            fx.sfxSource.PlayOneShot(fx.dayPassedClip, 0.75f * Volume);
        }

        public static void PlayPageTurn()
        {
            NotebookSoundFX fx = EnsureInstance();
            if (fx.sfxSource == null || fx.pageTurnClip == null || IsMuted || Volume <= 0.001f) return;
            fx.sfxSource.PlayOneShot(fx.pageTurnClip, 0.70f * Volume);
        }

        private static AudioClip CreateSoftTokClickClip()
        {
            const int sampleRate = 44100;
            int samples = Mathf.RoundToInt(sampleRate * 0.06f);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float norm = (float)i / samples;
                // Yumuşak ama net tok vuruş
                float env = Mathf.Exp(-norm * 5.8f) * (1f - norm);
                float freq = Mathf.Lerp(240f, 110f, norm);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.78f
                           + Mathf.Sin(2f * Mathf.PI * (freq * 2.0f) * t) * 0.22f;
                data[i] = Mathf.Clamp(tone * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SoftTokClick", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateBattleAlertClip()
        {
            const int sampleRate = 44100;
            int samples = Mathf.RoundToInt(sampleRate * 0.38f);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                // İki derin davul vuruşu + hafif borazan harmonisi (0.00s ve 0.15s)
                float hit1 = t < 0.16f ? Mathf.Exp(-t * 16f) : 0f;
                float t2 = t - 0.15f;
                float hit2 = t2 >= 0f ? Mathf.Exp(-t2 * 10f) : 0f;

                float drum = Mathf.Sin(2f * Mathf.PI * 98f * t) * 0.65f
                           + Mathf.Sin(2f * Mathf.PI * 147f * t) * 0.25f;
                float horn = Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.18f * (t >= 0.12f ? Mathf.Exp(-(t - 0.12f) * 6f) : 0f);

                data[i] = Mathf.Clamp(drum * (hit1 + hit2 * 1.15f) + horn, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("BattleAlert", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateDayPassedClip()
        {
            const int sampleRate = 44100;
            int samples = Mathf.RoundToInt(sampleRate * 0.45f);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                // İki yumuşak zil/çan notası (gün geçişi bildirimi)
                float note1 = t < 0.22f ? Mathf.Sin(2f * Mathf.PI * 523.25f * t) * Mathf.Exp(-t * 10f) : 0f;
                float t2 = t - 0.14f;
                float note2 = t2 >= 0f ? Mathf.Sin(2f * Mathf.PI * 659.25f * t2) * Mathf.Exp(-t2 * 7.5f) : 0f;
                data[i] = Mathf.Clamp((note1 + note2) * 0.55f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("DayPassedChime", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreatePageTurnClip()
        {
            const int sampleRate = 44100;
            int samples = Mathf.RoundToInt(sampleRate * 0.24f);
            float[] data = new float[samples];
            System.Random rng = new System.Random(1337);
            float prev = 0f;
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                // İki aşamalı kağıt hışırtısı zarfı (parmak kaldırma + sayfa kayması)
                float env = Mathf.Sin(norm * Mathf.PI) * Mathf.Exp(-norm * 1.4f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Band-pass benzeri kağıt dokusu
                float hp = white - prev * 0.75f;
                prev = white;
                lp = lp * 0.55f + hp * 0.45f;
                data[i] = Mathf.Clamp(lp * env * 0.85f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("PageTurn", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
