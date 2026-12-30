using System.Collections;
using MonsterKnight.Economy;
using MonsterKnight.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Minimal zero-wall-of-text Wave 1-3 signposting (KM-P5-T07):
    /// 1) Brief top-center WAVE banner + ultra-short goal cue (e.g. SLAY -> GRAB GREEN CANS).
    /// 2) Pulsing neon ground beacon ring at the first SpawnPoint when a wave starts.
    /// 3) Compact edge directional indicator when an active spawn/enemy/pickup is off-screen.
    /// </summary>
    public class WaveSignpostUI : MonoBehaviour
    {
        private static readonly Color MonsterDarkBg = new Color(0.051f, 0.059f, 0.055f, 0.9f);
        private static readonly Color NeonGreen = new Color(0.2667f, 1f, 0.102f, 1f);
        private static readonly Color EnemyRed = new Color(1f, 0.302f, 0.1804f, 1f);
        private static readonly Color CrispLight = new Color(0.94f, 0.97f, 0.95f, 1f);

        [Header("References")]
        [SerializeField] private WaveSpawner waveSpawner;

        [Header("Banner Timing")]
        [SerializeField, Min(0.5f)] private float bannerHoldDuration = 1.7f;
        [SerializeField, Min(0.1f)] private float bannerFadeDuration = 0.45f;
        [SerializeField, Min(0.5f)] private float spawnBeaconDuration = 2.6f;

        [Header("Beacon Visual")]
        [SerializeField, Min(0.4f)] private float beaconBaseRadius = 1.35f;

        private readonly UiModalGuard _modalGuard = new UiModalGuard();

        private GameObject _bannerRoot;
        private CanvasGroup _bannerCanvasGroup;
        private Text _bannerTitleText;
        private Text _bannerSubText;
        private Outline _bannerOutline;

        private GameObject _edgeArrowRoot;
        private RectTransform _edgeArrowRect;
        private Text _edgeArrowText;
        private Outline _edgeArrowOutline;

        private GameObject _beaconRoot;
        private LineRenderer _beaconLine;
        private Material _beaconMat;

        private Coroutine _bannerRoutine;
        private Coroutine _beaconRoutine;
        private float _waveStartGraceTimer;
        private Vector3 _lastFirstSpawnPos;
        private bool _subscribed;

        private void Awake()
        {
            BuildUiIfNeeded();
            BuildWorldBeaconIfNeeded();
            _modalGuard.CacheReferences();
            ResolveWaveSpawner();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void Start()
        {
            Subscribe();
            if (waveSpawner != null && waveSpawner.IsWaveActive && waveSpawner.CurrentWaveNumber > 0)
            {
                HandleWaveStarted(waveSpawner.CurrentWaveNumber, waveSpawner.GetFirstSpawnPosition());
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (_beaconRoot != null)
            {
                Destroy(_beaconRoot);
            }

            if (_beaconMat != null)
            {
                Destroy(_beaconMat);
                _beaconMat = null;
            }
        }

        private void Update()
        {
            if (_waveStartGraceTimer > 0f)
            {
                _waveStartGraceTimer -= Time.unscaledDeltaTime;
            }

            bool blocked = _modalGuard.IsAnyModalVisible();
            if (_bannerRoot != null && blocked && _bannerRoot.activeSelf)
            {
                _bannerRoot.SetActive(false);
            }

            UpdateEdgeIndicator(blocked);
        }

        private void HandleWaveStarted(int waveNumber, Vector3 firstSpawnPos)
        {
            _lastFirstSpawnPos = firstSpawnPos;
            _waveStartGraceTimer = spawnBeaconDuration;

            ShowWaveBanner(waveNumber);
            ShowSpawnBeacon(firstSpawnPos);
        }

        private void ShowWaveBanner(int waveNumber)
        {
            if (_bannerRoot == null || _modalGuard.IsAnyModalVisible())
            {
                return;
            }

            bool hasHorseman = waveNumber >= 5;
            if (_bannerTitleText != null)
            {
                _bannerTitleText.text = $"WAVE {waveNumber}";
                _bannerTitleText.color = hasHorseman ? EnemyRed : NeonGreen;
            }

            if (_bannerSubText != null)
            {
                _bannerSubText.text = waveNumber switch
                {
                    1 => "SLAY SKELETONS  •  GRAB MONSTER BLOOD",
                    2 or 3 or 4 => "RANGED MAGES INCOMING",
                    5 or 6 or 7 => "HORSEMAN BOSS INCOMING",
                    _ => "DOUBLE HORSEMAN ASSAULT"
                };
            }

            if (_bannerOutline != null)
            {
                _bannerOutline.effectColor = hasHorseman
                    ? new Color(EnemyRed.r, EnemyRed.g, EnemyRed.b, 0.85f)
                    : new Color(NeonGreen.r, NeonGreen.g, NeonGreen.b, 0.85f);
            }

            if (_bannerRoutine != null)
            {
                StopCoroutine(_bannerRoutine);
            }

            _bannerRoutine = StartCoroutine(BannerFadeRoutine());
        }

        private IEnumerator BannerFadeRoutine()
        {
            _bannerRoot.SetActive(true);
            if (_bannerCanvasGroup != null)
            {
                _bannerCanvasGroup.alpha = 0f;
            }

            float fadeIn = 0.2f;
            float t = 0f;
            while (t < fadeIn)
            {
                t += Time.unscaledDeltaTime;
                if (_bannerCanvasGroup != null)
                {
                    _bannerCanvasGroup.alpha = Mathf.Clamp01(t / fadeIn);
                }

                yield return null;
            }

            if (_bannerCanvasGroup != null)
            {
                _bannerCanvasGroup.alpha = 1f;
            }

            yield return new WaitForSecondsRealtime(bannerHoldDuration);

            t = 0f;
            while (t < bannerFadeDuration)
            {
                t += Time.unscaledDeltaTime;
                if (_bannerCanvasGroup != null)
                {
                    _bannerCanvasGroup.alpha = 1f - Mathf.Clamp01(t / bannerFadeDuration);
                }

                yield return null;
            }

            _bannerRoot.SetActive(false);
            _bannerRoutine = null;
        }

        private void ShowSpawnBeacon(Vector3 worldPos)
        {
            if (_beaconRoot == null || _beaconLine == null)
            {
                return;
            }

            _beaconRoot.transform.position = worldPos + Vector3.up * 0.08f;
            if (_beaconRoutine != null)
            {
                StopCoroutine(_beaconRoutine);
            }

            _beaconRoutine = StartCoroutine(SpawnBeaconRoutine());
        }

        private IEnumerator SpawnBeaconRoutine()
        {
            _beaconRoot.SetActive(true);
            float elapsed = 0f;

            while (elapsed < spawnBeaconDuration)
            {
                elapsed += Time.deltaTime;
                float norm = Mathf.Clamp01(elapsed / spawnBeaconDuration);
                float pulse = 1f + 0.28f * Mathf.Sin(elapsed * 7f);
                UpdateBeaconRingPoints(beaconBaseRadius * pulse);

                Color c = Color.Lerp(NeonGreen, EnemyRed, 0.35f);
                c.a = Mathf.Clamp01((1f - norm) * 1.4f);
                _beaconLine.startColor = c;
                _beaconLine.endColor = c;

                yield return null;
            }

            _beaconRoot.SetActive(false);
            _beaconRoutine = null;
        }

        private void UpdateEdgeIndicator(bool blocked)
        {
            if (_edgeArrowRoot == null)
            {
                return;
            }

            Camera cam = Camera.main;
            if (blocked || cam == null || waveSpawner == null || !waveSpawner.IsWaveActive)
            {
                _edgeArrowRoot.SetActive(false);
                return;
            }

            Vector3 refPos = waveSpawner.PlayerTarget != null ? waveSpawner.PlayerTarget.position : cam.transform.position;
            bool hasTarget = false;
            Vector3 targetWorld = Vector3.zero;
            string label = "SPAWN";
            Color accent = NeonGreen;

            if (TryGetNearestActiveCan(refPos, out Vector3 canPos))
            {
                hasTarget = true;
                targetWorld = canPos + Vector3.up * 0.4f;
                label = "CAN";
                accent = NeonGreen;
            }
            else if (waveSpawner.TryGetNearestLiveEnemyPosition(refPos, out Vector3 enemyPos))
            {
                hasTarget = true;
                targetWorld = enemyPos + Vector3.up * 1.0f;
                label = "ENEMY";
                accent = EnemyRed;
            }
            else if (_waveStartGraceTimer > 0f)
            {
                hasTarget = true;
                targetWorld = _lastFirstSpawnPos + Vector3.up * 0.9f;
                label = "SPAWN";
                accent = NeonGreen;
            }

            if (!hasTarget)
            {
                _edgeArrowRoot.SetActive(false);
                return;
            }

            Vector3 viewport = cam.WorldToViewportPoint(targetWorld);
            bool inFront = viewport.z > 0f;
            bool onScreen = inFront && viewport.x >= 0.08f && viewport.x <= 0.92f && viewport.y >= 0.1f && viewport.y <= 0.9f;

            if (onScreen)
            {
                _edgeArrowRoot.SetActive(false);
                return;
            }

            // Flip X/Y when target is behind camera so the arrow points the shortest turn direction.
            if (!inFront)
            {
                viewport.x = 1f - viewport.x;
                viewport.y = 1f - viewport.y;
            }

            float dx = viewport.x - 0.5f;
            float dy = viewport.y - 0.5f;
            Vector2 dir = new Vector2(dx, dy).normalized;
            if (dir.sqrMagnitude < 0.001f)
            {
                dir = Vector2.right;
            }

            _edgeArrowRoot.SetActive(true);
            if (_edgeArrowRect != null)
            {
                RectTransform parentRect = _edgeArrowRect.parent as RectTransform;
                float halfW = parentRect != null && parentRect.rect.width > 10f
                    ? Mathf.Max(320f, parentRect.rect.width * 0.41f)
                    : 620f;
                float halfH = parentRect != null && parentRect.rect.height > 10f
                    ? Mathf.Max(180f, parentRect.rect.height * 0.34f)
                    : 260f;
                float xPos = Mathf.Clamp(dir.x * halfW, -halfW, halfW);
                float yPos = Mathf.Clamp(dir.y * halfH, -halfH, halfH);
                _edgeArrowRect.anchoredPosition = new Vector2(xPos, yPos);
            }

            if (_edgeArrowText != null)
            {
                string dirArrow = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y)
                    ? (dir.x >= 0f ? ">" : "<")
                    : (dir.y >= 0f ? "^" : "v");
                _edgeArrowText.text = dir.x >= 0f ? $"{label} {dirArrow}" : $"{dirArrow} {label}";
                _edgeArrowText.color = accent;
            }

            if (_edgeArrowOutline != null)
            {
                _edgeArrowOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.8f);
            }
        }

        private static bool TryGetNearestActiveCan(Vector3 origin, out Vector3 position)
        {
            float bestDistSq = float.MaxValue;
            position = Vector3.zero;
            bool found = false;

            for (int i = CanPickupCollector.ActivePickups.Count - 1; i >= 0; i--)
            {
                CanPickupCollector pickup = CanPickupCollector.ActivePickups[i];
                if (pickup == null || !pickup.isActiveAndEnabled)
                {
                    continue;
                }

                float dSq = (pickup.transform.position - origin).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    position = pickup.transform.position;
                    found = true;
                }
            }

            return found;
        }

        private void ResolveWaveSpawner()
        {
            if (waveSpawner == null)
            {
                waveSpawner = FindAnyObjectByType<WaveSpawner>(FindObjectsInactive.Include);
            }
        }

        private void Subscribe()
        {
            ResolveWaveSpawner();
            if (_subscribed || waveSpawner == null)
            {
                return;
            }

            waveSpawner.OnWaveStarted += HandleWaveStarted;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed || waveSpawner == null)
            {
                return;
            }

            waveSpawner.OnWaveStarted -= HandleWaveStarted;
            _subscribed = false;
        }

        private void BuildUiIfNeeded()
        {
            if (_bannerRoot != null)
            {
                return;
            }

            Transform existing = transform.Find("WaveSignpostBanner");
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }

            _bannerRoot = new GameObject("WaveSignpostBanner");
            _bannerRoot.layer = gameObject.layer;
            _bannerRoot.transform.SetParent(transform, false);

            RectTransform bannerRect = _bannerRoot.AddComponent<RectTransform>();
            bannerRect.anchorMin = new Vector2(0.5f, 1f);
            bannerRect.anchorMax = new Vector2(0.5f, 1f);
            bannerRect.pivot = new Vector2(0.5f, 1f);
            bannerRect.anchoredPosition = new Vector2(0f, -92f);
            bannerRect.sizeDelta = new Vector2(460f, 68f);

            Image bg = _bannerRoot.AddComponent<Image>();
            bg.color = MonsterDarkBg;
            bg.raycastTarget = false;

            _bannerOutline = _bannerRoot.AddComponent<Outline>();
            _bannerOutline.effectColor = new Color(NeonGreen.r, NeonGreen.g, NeonGreen.b, 0.85f);
            _bannerOutline.effectDistance = new Vector2(2f, -2f);

            _bannerCanvasGroup = _bannerRoot.AddComponent<CanvasGroup>();
            _bannerCanvasGroup.interactable = false;
            _bannerCanvasGroup.blocksRaycasts = false;

            _bannerTitleText = CreateLabel("WaveTitle", _bannerRoot.transform, new Vector2(0f, 12f), new Vector2(-24f, 34f), 24, NeonGreen);
            _bannerSubText = CreateLabel("WaveCue", _bannerRoot.transform, new Vector2(0f, -15f), new Vector2(-24f, 22f), 14, CrispLight);
            _bannerRoot.SetActive(false);

            _edgeArrowRoot = new GameObject("WaveEdgeArrow");
            _edgeArrowRoot.layer = gameObject.layer;
            _edgeArrowRoot.transform.SetParent(transform, false);

            _edgeArrowRect = _edgeArrowRoot.AddComponent<RectTransform>();
            _edgeArrowRect.anchorMin = new Vector2(0.5f, 0.5f);
            _edgeArrowRect.anchorMax = new Vector2(0.5f, 0.5f);
            _edgeArrowRect.pivot = new Vector2(0.5f, 0.5f);
            _edgeArrowRect.sizeDelta = new Vector2(124f, 34f);

            Image arrowBg = _edgeArrowRoot.AddComponent<Image>();
            arrowBg.color = MonsterDarkBg;
            arrowBg.raycastTarget = false;

            _edgeArrowOutline = _edgeArrowRoot.AddComponent<Outline>();
            _edgeArrowOutline.effectColor = new Color(NeonGreen.r, NeonGreen.g, NeonGreen.b, 0.8f);
            _edgeArrowOutline.effectDistance = new Vector2(1.5f, -1.5f);

            _edgeArrowText = CreateLabel("Label", _edgeArrowRoot.transform, Vector2.zero, Vector2.zero, 14, NeonGreen);
            _edgeArrowRoot.SetActive(false);
        }

        private void BuildWorldBeaconIfNeeded()
        {
            if (_beaconRoot != null)
            {
                return;
            }

            _beaconRoot = new GameObject("WaveSpawnBeacon");
            _beaconLine = _beaconRoot.AddComponent<LineRenderer>();
            _beaconLine.useWorldSpace = false;
            _beaconLine.loop = true;
            _beaconLine.positionCount = 28;
            _beaconLine.startWidth = 0.08f;
            _beaconLine.endWidth = 0.08f;
            _beaconLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _beaconLine.receiveShadows = false;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                _beaconMat = new Material(shader) { name = "Mat_WaveSpawnBeacon_Runtime" };
                _beaconLine.sharedMaterial = _beaconMat;
            }

            UpdateBeaconRingPoints(beaconBaseRadius);
            _beaconRoot.SetActive(false);
        }

        private void UpdateBeaconRingPoints(float radius)
        {
            if (_beaconLine == null)
            {
                return;
            }

            int count = _beaconLine.positionCount;
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f;
                _beaconLine.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }
        }

        private static Text CreateLabel(string name, Transform parent, Vector2 offset, Vector2 sizeDelta, int fontSize, Color color)
        {
            GameObject go = new GameObject(name);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);

            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = sizeDelta == Vector2.zero ? Vector2.zero : new Vector2(0f, 0.5f);
            rect.anchorMax = sizeDelta == Vector2.zero ? Vector2.one : new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = sizeDelta;

            Text txt = go.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = Mathf.Max(10, fontSize - 5);
            txt.resizeTextMaxSize = fontSize;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.raycastTarget = false;

            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(0f, -1.5f);

            return txt;
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Preview Wave 1 Signpost")]
        private void DebugPreviewWave1()
        {
            Vector3 pos = waveSpawner != null ? waveSpawner.GetFirstSpawnPosition() : Vector3.zero;
            HandleWaveStarted(1, pos);
        }
#endif
    }
}
