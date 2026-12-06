using System.Collections.Generic;
using UnityEngine;
using TunaGame.Core;
using TunaGame.Enemies;

namespace TunaGame.Audio
{
    /// <summary>
    /// Full procedural audio engine with adaptive 3-layer Elven Forest soundtrack
    /// (Calm -> Suspicious -> Chase crossfade), spatialized enemy footsteps,
    /// rich gameplay & UI SFX, and Master/Music/SFX volume controls.
    /// </summary>
    public class ProceduralAudio : MonoBehaviour
    {
        public static ProceduralAudio Instance { get; private set; }

        private AudioSource sfxSource;
        private AudioSource spatialSfxSource;
        private AudioSource uiSource;

        // 3 adaptive ambient/music layers
        private AudioSource calmMusicSource;
        private AudioSource tenseMusicSource;
        private AudioSource chaseMusicSource;

        private EnemyState targetMusicState = EnemyState.Patrol;
        private float calmWeight = 1f;
        private float tenseWeight = 0f;
        private float chaseWeight = 0f;

        // Gameplay SFX Clips
        private AudioClip jumpClip;
        private AudioClip landClip;
        private AudioClip footstepWalkClip;
        private AudioClip footstepCrouchClip;
        private AudioClip enemyStepClip;
        private AudioClip bushRustleClip;
        private AudioClip platformCrackClip;
        private AudioClip platformCollapseClip;
        private AudioClip checkpointClip;
        private AudioClip portalEnterClip;
        private AudioClip alertClip;
        private AudioClip suspiciousClip;
        private AudioClip victoryClip;
        private AudioClip fallClip;

        // UI SFX Clips
        private AudioClip uiHoverClip;
        private AudioClip uiClickClip;
        private AudioClip uiPauseClip;

        // Adaptive Music Clips
        private AudioClip calmMusicClip;
        private AudioClip tenseMusicClip;
        private AudioClip chaseMusicClip;

        private readonly List<AudioClip> generatedClips = new List<AudioClip>();

        private float MasterVol => SaveSystem.Settings.masterVolume;
        private float MusicVol => SaveSystem.Settings.musicVolume * MasterVol;
        private float SfxVol => SaveSystem.Settings.sfxVolume * MasterVol;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            sfxSource = gameObject.AddComponent<AudioSource>();
            spatialSfxSource = gameObject.AddComponent<AudioSource>();
            uiSource = gameObject.AddComponent<AudioSource>();

            calmMusicSource = CreateMusicSource();
            tenseMusicSource = CreateMusicSource();
            chaseMusicSource = CreateMusicSource();

            GenerateAllClips();
        }

        private AudioSource CreateMusicSource()
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.volume = 0f;
            return src;
        }

        private void OnEnable()
        {
            GameEvents.HighestEnemyAlertChanged += HandleEnemyAlertChanged;
            GameEvents.SettingsChanged += ApplyVolumeSettings;
        }

        private void OnDisable()
        {
            GameEvents.HighestEnemyAlertChanged -= HandleEnemyAlertChanged;
            GameEvents.SettingsChanged -= ApplyVolumeSettings;
        }

        private void Start()
        {
            calmMusicSource.clip = calmMusicClip;
            tenseMusicSource.clip = tenseMusicClip;
            chaseMusicSource.clip = chaseMusicClip;

            calmMusicSource.Play();
            tenseMusicSource.Play();
            chaseMusicSource.Play();

            ApplyVolumeSettings();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime * 2.2f;
            float targetCalm = targetMusicState == EnemyState.Patrol || targetMusicState == EnemyState.Return ? 1f : 0.35f;
            float targetTense = targetMusicState == EnemyState.Suspicious ? 0.85f : (targetMusicState == EnemyState.AlertChase ? 0.55f : 0f);
            float targetChase = targetMusicState == EnemyState.AlertChase ? 0.95f : 0f;

            calmWeight = Mathf.Lerp(calmWeight, targetCalm, dt);
            tenseWeight = Mathf.Lerp(tenseWeight, targetTense, dt);
            chaseWeight = Mathf.Lerp(chaseWeight, targetChase, dt);

            ApplyMusicMix();
        }

        private void HandleEnemyAlertChanged(EnemyState state)
        {
            targetMusicState = state;
        }

        public void ApplyVolumeSettings()
        {
            ApplyMusicMix();
        }

        private void ApplyMusicMix()
        {
            float baseMusic = MusicVol * 0.30f;
            if (calmMusicSource != null) calmMusicSource.volume = calmWeight * baseMusic;
            if (tenseMusicSource != null) tenseMusicSource.volume = tenseWeight * baseMusic;
            if (chaseMusicSource != null) chaseMusicSource.volume = chaseWeight * baseMusic * 1.15f;
        }

        private void GenerateAllClips()
        {
            jumpClip = Track(CreateToneClip("Jump", 0.16f, 300f, 640f, WaveType.Sine, 0.38f));
            landClip = Track(CreateToneClip("Land", 0.10f, 150f, 65f, WaveType.Noise, 0.25f));
            footstepWalkClip = Track(CreateToneClip("StepWalk", 0.06f, 220f, 110f, WaveType.Noise, 0.16f));
            footstepCrouchClip = Track(CreateToneClip("StepCrouch", 0.05f, 140f, 90f, WaveType.Noise, 0.07f));
            enemyStepClip = Track(CreateToneClip("EnemyStep", 0.11f, 105f, 48f, WaveType.Triangle, 0.35f));
            bushRustleClip = Track(CreateFilteredRustleClip("BushRustle", 0.24f, 0.28f));
            platformCrackClip = Track(CreateToneClip("PlatCrack", 0.18f, 420f, 140f, WaveType.Sawtooth, 0.30f));
            platformCollapseClip = Track(CreateToneClip("PlatCollapse", 0.38f, 180f, 52f, WaveType.Noise, 0.45f));
            checkpointClip = Track(CreateArpeggioClip("Checkpoint", 0.45f, new[] { 523.25f, 659.25f, 783.99f }, 0.38f));
            portalEnterClip = Track(CreateArpeggioClip("PortalEnter", 0.65f, new[] { 392f, 523.25f, 659.25f, 1046.5f }, 0.36f));

            alertClip = Track(CreateToneClip("Alert", 0.32f, 580f, 260f, WaveType.Sawtooth, 0.50f));
            suspiciousClip = Track(CreateToneClip("Suspicious", 0.22f, 290f, 420f, WaveType.Triangle, 0.32f));
            victoryClip = Track(CreateArpeggioClip("Victory", 0.85f, new[] { 440f, 554.37f, 659.25f, 880f }, 0.45f));
            fallClip = Track(CreateToneClip("Fall", 0.35f, 240f, 70f, WaveType.Noise, 0.45f));

            uiHoverClip = Track(CreateToneClip("UIHover", 0.05f, 540f, 620f, WaveType.Sine, 0.16f));
            uiClickClip = Track(CreateToneClip("UIClick", 0.08f, 440f, 720f, WaveType.Triangle, 0.25f));
            uiPauseClip = Track(CreateToneClip("UIPause", 0.14f, 480f, 320f, WaveType.Sine, 0.26f));

            calmMusicClip = Track(CreateCalmForestLoop(8.0f));
            tenseMusicClip = Track(CreateTensePulseLoop(4.0f));
            chaseMusicClip = Track(CreateChasePulseLoop(2.0f));
        }

        private AudioClip Track(AudioClip clip)
        {
            if (clip != null) generatedClips.Add(clip);
            return clip;
        }

        // --- Public SFX Playback API ---
        public void PlayJump() => PlayClip(jumpClip, 0.55f, Random.Range(0.95f, 1.08f));
        public void PlayLand() => PlayClip(landClip, 0.42f, Random.Range(0.9f, 1.1f));
        public void PlayFootstep(bool crouching) => PlayClip(crouching ? footstepCrouchClip : footstepWalkClip, crouching ? 0.32f : 0.45f, Random.Range(0.88f, 1.15f));
        public void PlayBushRustle() => PlayClip(bushRustleClip, 0.55f, Random.Range(0.92f, 1.12f));
        public void PlayPlatformCrack() => PlayClip(platformCrackClip, 0.55f, Random.Range(0.92f, 1.06f));
        public void PlayPlatformCollapse() => PlayClip(platformCollapseClip, 0.65f, Random.Range(0.9f, 1.05f));
        public void PlayCheckpoint() => PlayClip(checkpointClip, 0.68f, 1.0f);
        public void PlayPortalEnter() => PlayClip(portalEnterClip, 0.62f, 1.0f);
        public void PlayAlert() => PlayClip(alertClip, 0.72f, 1.0f);
        public void PlaySuspicious() => PlayClip(suspiciousClip, 0.50f, 1.0f);
        public void PlayVictory() => PlayClip(victoryClip, 0.72f, 1.0f);
        public void PlayFall() => PlayClip(fallClip, 0.65f, 1.0f);

        public void PlayUIHover() => PlayUIClip(uiHoverClip, 0.35f);
        public void PlayUIClick() => PlayUIClip(uiClickClip, 0.52f);
        public void PlayUIPause() => PlayUIClip(uiPauseClip, 0.50f);

        /// <summary>
        /// Stereo-panned, distance-attenuated enemy footstep so player feels guardian proximity.
        /// </summary>
        public void PlayEnemyFootstep(Vector3 enemyPos, Vector3 listenerPos)
        {
            if (spatialSfxSource == null || enemyStepClip == null) return;
            float dist = Vector2.Distance(enemyPos, listenerPos);
            const float maxHearingDist = 14f;
            if (dist > maxHearingDist) return;

            float atten = Mathf.Pow(1f - Mathf.Clamp01(dist / maxHearingDist), 1.6f);
            float pan = Mathf.Clamp((enemyPos.x - listenerPos.x) / 9f, -0.85f, 0.85f);

            spatialSfxSource.panStereo = pan;
            spatialSfxSource.pitch = Random.Range(0.88f, 1.04f);
            spatialSfxSource.PlayOneShot(enemyStepClip, atten * 0.55f * SfxVol);
        }

        private void PlayClip(AudioClip clip, float vol = 1f, float pitch = 1f)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.pitch = pitch;
                sfxSource.PlayOneShot(clip, vol * SfxVol);
            }
        }

        private void PlayUIClip(AudioClip clip, float vol = 1f)
        {
            if (uiSource != null && clip != null)
            {
                uiSource.PlayOneShot(clip, vol * SfxVol);
            }
        }

        // --- Procedural Synthesis ---
        private enum WaveType { Sine, Triangle, Sawtooth, Noise }

        private AudioClip CreateToneClip(string clipName, float duration, float startFreq, float endFreq, WaveType type, float amplitude)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.Max(64, Mathf.FloorToInt(sampleRate * duration));
            float[] data = new float[sampleCount];
            float phase = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sampleRate;

                float sample = 0f;
                switch (type)
                {
                    case WaveType.Sine: sample = Mathf.Sin(phase); break;
                    case WaveType.Triangle: sample = Mathf.PingPong(phase / Mathf.PI, 1f) * 2f - 1f; break;
                    case WaveType.Sawtooth: sample = (phase / (2f * Mathf.PI) % 1f) * 2f - 1f; break;
                    case WaveType.Noise: sample = (Random.value * 2f - 1f) * (1f - t); break;
                }

                float attack = Mathf.Clamp01(t * 20f);
                float release = 1f - t;
                data[i] = sample * attack * release * amplitude;
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateFilteredRustleClip(string clipName, float duration, float amplitude)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.FloorToInt(sampleRate * duration);
            float[] data = new float[sampleCount];
            float prev = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float white = Random.value * 2f - 1f;
                // Gentle low-pass smoothing for leafy rustle texture
                prev = prev * 0.72f + white * 0.28f;
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = prev * env * amplitude;
            }
            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateArpeggioClip(string clipName, float duration, float[] freqs, float amplitude)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.FloorToInt(sampleRate * duration);
            float[] data = new float[sampleCount];
            int noteSamples = sampleCount / freqs.Length;

            for (int i = 0; i < sampleCount; i++)
            {
                int noteIndex = Mathf.Clamp(i / noteSamples, 0, freqs.Length - 1);
                float freq = freqs[noteIndex];
                float tSec = i / (float)sampleRate;
                float sample = Mathf.Sin(2f * Mathf.PI * freq * tSec) * 0.75f
                             + Mathf.Sin(2f * Mathf.PI * freq * 2f * tSec) * 0.25f;

                float noteProgress = (float)(i % noteSamples) / noteSamples;
                float envelope = Mathf.Clamp01(noteProgress * 15f) * (1f - noteProgress * 0.55f);
                data[i] = sample * envelope * amplitude;
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateCalmForestLoop(float duration)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.FloorToInt(sampleRate * duration);
            float[] data = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                // Seamless looping frequencies (multiples of 1/duration or gentle harmonic drone)
                float s1 = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.32f;
                float s2 = Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.22f;
                float s3 = Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.14f;
                float s4 = Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.08f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.25f * t));
                float shimmer = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
                data[i] = (s1 + s2 + s3 + s4) * shimmer;
            }

            AudioClip clip = AudioClip.Create("ForestCalmLoop", sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateTensePulseLoop(float duration)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.FloorToInt(sampleRate * duration);
            float[] data = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                // Minor tension interval (A2 + Bb2 subtle beat + E3)
                float pulse = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 1.5f * t);
                float low = Mathf.Sin(2f * Mathf.PI * 82.4f * t) * 0.4f;
                float minor = Mathf.Sin(2f * Mathf.PI * 123.5f * t) * 0.22f;
                data[i] = (low + minor) * pulse;
            }

            AudioClip clip = AudioClip.Create("ForestTenseLoop", sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateChasePulseLoop(float duration)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.FloorToInt(sampleRate * duration);
            float[] data = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                // Rhythmic driving pulse (4 beats per 2s = 120 BPM)
                float beat = Mathf.Repeat(t * 2f, 1f);
                float thump = Mathf.Exp(-beat * 7f) * Mathf.Sin(2f * Mathf.PI * (95f - beat * 40f) * t);
                float urgency = Mathf.Sin(2f * Mathf.PI * 196f * t) * (0.25f + 0.25f * Mathf.Sin(2f * Mathf.PI * 4f * t));
                data[i] = (thump * 0.55f + urgency * 0.35f);
            }

            AudioClip clip = AudioClip.Create("ForestChaseLoop", sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < generatedClips.Count; i++)
            {
                if (generatedClips[i] != null) Destroy(generatedClips[i]);
            }
            generatedClips.Clear();
            if (Instance == this) Instance = null;
        }
    }
}
