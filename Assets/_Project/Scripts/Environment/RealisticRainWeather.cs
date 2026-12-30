using UnityEngine;
using UnityEngine.Audio;

namespace MonsterKnight.Environment
{
    /// <summary>
    /// Self-contained realistic rain weather system (zero external assets required!):
    /// 1. Wind-slanted stretched raindrop streaks following the active camera.
    /// 2. Expanding wet-stone splash ripples across the arena floor around the player.
    /// 3. Subtle low drifting mist puffs for dramatic depth.
    /// 4. Seamless ambient rain audio loop (routed to AudioMixerGroup if assigned).
    /// </summary>
    public class RealisticRainWeather : MonoBehaviour
    {
        [Header("Rain Intensity")]
        [SerializeField, Range(100, 1800)] private int rainDropRate = 750;
        [SerializeField] private Vector3 windVelocity = new Vector3(2.8f, -23f, 1.4f);
        [SerializeField] private float rainBoxSize = 26f;
        [SerializeField] private float rainSpawnHeight = 14f;
        [SerializeField] private float groundRippleY = 0.06f;

        [Header("Rain Visual Style")]
        [SerializeField] private Color streakColor = new Color(0.76f, 0.85f, 0.96f, 0.42f);
        [SerializeField] private Color splashColor = new Color(0.78f, 0.88f, 0.98f, 0.34f);
        [SerializeField] private Color mistColor = new Color(0.45f, 0.52f, 0.62f, 0.06f);

        [Header("Audio Ambience")]
        [SerializeField] private AudioClip rainAmbienceClip;
        [SerializeField, Range(0f, 1f)] private float rainVolume = 0.42f;
        [SerializeField] private AudioMixerGroup outputMixerGroup;

        private Transform _rainFollower;
        private Transform _splashFollower;
        private AudioSource _rainAudio;

        private static Material _streakMat;
        private static Material _splashMat;
        private static Material _mistMat;
        private static Texture2D _streakTex;
        private static Texture2D _splashTex;
        private static Texture2D _mistTex;

        private void Awake()
        {
            BuildRainSystem();
            SetupRainAudio();
        }

        private void OnDestroy()
        {
            if (_rainAudio != null)
            {
                _rainAudio.Stop();
            }
        }

        public void SetMixerGroup(AudioMixerGroup group)
        {
            outputMixerGroup = group;
            if (_rainAudio != null)
            {
                _rainAudio.outputAudioMixerGroup = group;
            }
        }

        public void SetVolume(float volume)
        {
            rainVolume = Mathf.Clamp01(volume);
            if (_rainAudio != null)
            {
                _rainAudio.volume = rainVolume;
            }
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 camPos = cam.transform.position;
            if (_rainFollower != null)
            {
                _rainFollower.position = new Vector3(camPos.x, camPos.y + rainSpawnHeight, camPos.z);
            }

            if (_splashFollower != null)
            {
                _splashFollower.position = new Vector3(camPos.x, groundRippleY, camPos.z);
            }
        }

        private void BuildRainSystem()
        {
            EnsureMaterials();

            // 1. Stretched Diagonal Falling Rain Streaks
            GameObject rainGo = new GameObject("RainStreaks");
            rainGo.transform.SetParent(transform, false);
            _rainFollower = rainGo.transform;

            ParticleSystem rainPs = rainGo.AddComponent<ParticleSystem>();
            rainPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = rainPs.main;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 0.95f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.032f, 0.055f);
            main.startColor = streakColor;
            main.maxParticles = 2400;

            var emission = rainPs.emission;
            emission.rateOverTime = rainDropRate;

            var shape = rainPs.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(rainBoxSize, 1.5f, rainBoxSize);

            var vel = rainPs.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(windVelocity.x - 0.8f, windVelocity.x + 0.8f);
            vel.y = new ParticleSystem.MinMaxCurve(windVelocity.y - 3f, windVelocity.y + 3f);
            vel.z = new ParticleSystem.MinMaxCurve(windVelocity.z - 0.8f, windVelocity.z + 0.8f);

            ParticleSystemRenderer rainRen = rainGo.GetComponent<ParticleSystemRenderer>();
            rainRen.renderMode = ParticleSystemRenderMode.Stretch;
            rainRen.velocityScale = 0.055f;
            rainRen.lengthScale = 5.2f;
            rainRen.sharedMaterial = _streakMat;
            rainRen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rainRen.receiveShadows = false;
            rainPs.Play();

            // 2. Wet-Stone Expanding Ground Splash Ripples
            GameObject splashGo = new GameObject("RainGroundSplashes");
            splashGo.transform.SetParent(transform, false);
            _splashFollower = splashGo.transform;

            ParticleSystem splashPs = splashGo.AddComponent<ParticleSystem>();
            splashPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var sMain = splashPs.main;
            sMain.loop = true;
            sMain.prewarm = true;
            sMain.simulationSpace = ParticleSystemSimulationSpace.World;
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.36f);
            sMain.startSpeed = 0f;
            sMain.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
            sMain.startColor = splashColor;
            sMain.maxParticles = 320;

            var sEmission = splashPs.emission;
            sEmission.rateOverTime = Mathf.RoundToInt(rainDropRate * 0.28f);

            var sShape = splashPs.shape;
            sShape.shapeType = ParticleSystemShapeType.Box;
            sShape.scale = new Vector3(rainBoxSize * 0.85f, 0.05f, rainBoxSize * 0.85f);

            var sSize = splashPs.sizeOverLifetime;
            sSize.enabled = true;
            sSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1.35f));

            var sCol = splashPs.colorOverLifetime;
            sCol.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            sCol.color = g;

            ParticleSystemRenderer sRen = splashGo.GetComponent<ParticleSystemRenderer>();
            sRen.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            sRen.sharedMaterial = _splashMat;
            sRen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sRen.receiveShadows = false;
            splashPs.Play();

            // 3. Subtle Low Drifting Storm Mist
            GameObject mistGo = new GameObject("RainMist");
            mistGo.transform.SetParent(rainGo.transform, false);
            mistGo.transform.localPosition = new Vector3(0f, -rainSpawnHeight + 1.4f, 0f);

            ParticleSystem mistPs = mistGo.AddComponent<ParticleSystem>();
            mistPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var mMain = mistPs.main;
            mMain.loop = true;
            mMain.prewarm = true;
            mMain.simulationSpace = ParticleSystemSimulationSpace.World;
            mMain.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.0f);
            mMain.startSpeed = 0f;
            mMain.startSize = new ParticleSystem.MinMaxCurve(7f, 12f);
            mMain.startColor = mistColor;
            mMain.maxParticles = 28;

            var mEmission = mistPs.emission;
            mEmission.rateOverTime = 3.5f;

            var mShape = mistPs.shape;
            mShape.shapeType = ParticleSystemShapeType.Box;
            mShape.scale = new Vector3(rainBoxSize * 1.1f, 2.0f, rainBoxSize * 1.1f);

            var mVel = mistPs.velocityOverLifetime;
            mVel.enabled = true;
            mVel.space = ParticleSystemSimulationSpace.World;
            mVel.x = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            mVel.y = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            mVel.z = new ParticleSystem.MinMaxCurve(0.4f, 1.0f);

            var mCol = mistPs.colorOverLifetime;
            mCol.enabled = true;
            Gradient mg = new Gradient();
            mg.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.35f), new GradientAlphaKey(0f, 1f) }
            );
            mCol.color = mg;

            ParticleSystemRenderer mRen = mistGo.GetComponent<ParticleSystemRenderer>();
            mRen.sharedMaterial = _mistMat;
            mRen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mRen.receiveShadows = false;
            mistPs.Play();
        }

        private void SetupRainAudio()
        {
            if (rainAmbienceClip == null)
            {
                return;
            }

            _rainAudio = GetComponent<AudioSource>();
            if (_rainAudio == null)
            {
                _rainAudio = gameObject.AddComponent<AudioSource>();
            }

            _rainAudio.clip = rainAmbienceClip;
            _rainAudio.loop = true;
            _rainAudio.spatialBlend = 0f;
            _rainAudio.volume = rainVolume;
            _rainAudio.playOnAwake = false;
            _rainAudio.outputAudioMixerGroup = outputMixerGroup;
            _rainAudio.Play();
        }

        private static void EnsureMaterials()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            }

            if (_streakMat == null)
            {
                if (_streakTex == null) _streakTex = BuildStreakTexture();
                _streakMat = new Material(shader)
                {
                    name = "Mat_RainStreak_Shared",
                    mainTexture = _streakTex,
                    hideFlags = HideFlags.HideAndDontSave
                };
            }

            if (_splashMat == null)
            {
                if (_splashTex == null) _splashTex = BuildRingTexture();
                _splashMat = new Material(shader)
                {
                    name = "Mat_RainSplash_Shared",
                    mainTexture = _splashTex,
                    hideFlags = HideFlags.HideAndDontSave
                };
            }

            if (_mistMat == null)
            {
                if (_mistTex == null) _mistTex = BuildSoftBlobTexture();
                _mistMat = new Material(shader)
                {
                    name = "Mat_RainMist_Shared",
                    mainTexture = _mistTex,
                    hideFlags = HideFlags.HideAndDontSave
                };
            }
        }

        private static Texture2D BuildStreakTexture()
        {
            int w = 8, h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float vy = Mathf.Sin(v * Mathf.PI); // Soft tapered head & tail
                for (int x = 0; x < w; x++)
                {
                    float u = (x / (float)(w - 1)) * 2f - 1f;
                    float vx = Mathf.Clamp01(1f - u * u);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, vx * vy * vy));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildRingTexture()
        {
            int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x / (float)(s - 1)) * 2f - 1f;
                    float dy = (y / (float)(s - 1)) * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Exp(-Mathf.Pow((d - 0.72f) / 0.14f, 2f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, d <= 1f ? ring : 0f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildSoftBlobTexture()
        {
            int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x / (float)(s - 1)) * 2f - 1f;
                    float dy = (y / (float)(s - 1)) * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
