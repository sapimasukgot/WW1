using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WW1GrandStrategy.Core;
using WW1GrandStrategy.Simulation;

namespace WW1GrandStrategy.Map
{
    public enum MapMode
    {
        Political,
        Terrain,
        Diplomacy,
        LogisticsTrade
    }

    public class MapModeRenderer : MonoBehaviour
    {
        public static MapModeRenderer Instance { get; private set; }

        [Header("References")]
        [SerializeField] private SpriteRenderer worldMapRenderer;
        [SerializeField] private Transform logisticsLinesRoot;
        [SerializeField] private Transform capitalMarkersRoot;
        [SerializeField] private GameAssetBank assetBank;

        public MapMode CurrentMode { get; private set; } = MapMode.Political;

        private Texture2D _paletteTex;
        private Material _mapMaterial;
        private readonly List<LineRenderer> _linePool = new();
        private readonly Dictionary<string, SpriteRenderer> _capitalBadges = new();
        private readonly Dictionary<string, SpriteRenderer> _capitalHatBadges = new();
        private readonly List<(TextMeshPro Label, bool IsMajorHub, float MaxFitScale, float MaxVisibleOrtho)> _cityLabels = new();
        private readonly Dictionary<string, (Vector3 Pos, float HalfWidth)> _cityLabelBounds = new();
        private Sprite _shadowDiscSprite;
        private Sprite _cityDotSprite;
        private Camera _mainCam;

        private static readonly int IndexTexId = Shader.PropertyToID("_IndexTex");
        private static readonly int PaletteTexId = Shader.PropertyToID("_PaletteTex");
        private static readonly int HoverIndexId = Shader.PropertyToID("_HoverIndex");
        private static readonly int SelectedIndexId = Shader.PropertyToID("_SelectedIndex");
        private static readonly int TintStrengthId = Shader.PropertyToID("_TintStrength");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            _paletteTex = new Texture2D(512, 1, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        private void Start()
        {
            WorldStateManager.Instance?.EnsureInitialized();
            if (assetBank == null) assetBank = GameAssetBank.Instance;

            if (worldMapRenderer != null)
            {
                _mapMaterial = Application.isPlaying ? worldMapRenderer.material : worldMapRenderer.sharedMaterial;
                _mapMaterial.SetTexture(PaletteTexId, _paletteTex);
            }

            if (WorldStateManager.Instance != null)
                WorldStateManager.Instance.OnWorldStateChanged += RefreshMapVisuals;
            if (LogisticsManager.Instance != null)
                LogisticsManager.Instance.OnLogisticsUpdated += RefreshLogisticsLines;
            if (ProvinceLookup.Instance != null)
            {
                ProvinceLookup.Instance.OnProvinceHovered += HandleHoverChanged;
                ProvinceLookup.Instance.OnProvinceSelected += HandleSelectionChanged;
            }

            SpawnMajorCityLabels();
            SpawnCapitalCountryballs();
            RefreshMapVisuals();
        }

        private void LateUpdate()
        {
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null) return;

            float capScale = Mathf.Clamp(_mainCam.orthographicSize * 0.013f, 0.032f, 0.068f);
            foreach (var sr in _capitalBadges.Values)
            {
                if (sr != null && sr.gameObject.activeSelf)
                    sr.transform.localScale = Vector3.one * capScale;
            }

            float ortho = _mainCam.orthographicSize;
            float baseCityScale = Mathf.Clamp(ortho * 0.0092f, 0.024f, 0.048f);
            foreach (var entry in _cityLabels)
            {
                if (entry.Label == null) continue;
                bool visible = ortho <= entry.MaxVisibleOrtho;
                if (entry.Label.gameObject.activeSelf != visible)
                    entry.Label.gameObject.SetActive(visible);
                if (visible)
                {
                    float clampedScale = Mathf.Min(baseCityScale, entry.MaxFitScale);
                    entry.Label.transform.localScale = Vector3.one * clampedScale;
                }
            }
        }

        private void OnDestroy()
        {
            if (WorldStateManager.Instance != null)
                WorldStateManager.Instance.OnWorldStateChanged -= RefreshMapVisuals;
            if (LogisticsManager.Instance != null)
                LogisticsManager.Instance.OnLogisticsUpdated -= RefreshLogisticsLines;
            if (ProvinceLookup.Instance != null)
            {
                ProvinceLookup.Instance.OnProvinceHovered -= HandleHoverChanged;
                ProvinceLookup.Instance.OnProvinceSelected -= HandleSelectionChanged;
            }
            if (Instance == this) Instance = null;
        }

        public void AssignRenderer(SpriteRenderer renderer, Transform linesRoot, Transform markersRoot, GameAssetBank bank = null)
        {
            worldMapRenderer = renderer;
            logisticsLinesRoot = linesRoot;
            capitalMarkersRoot = markersRoot;
            if (bank != null) assetBank = bank;
            if (worldMapRenderer != null)
            {
                _mapMaterial = Application.isPlaying ? worldMapRenderer.material : worldMapRenderer.sharedMaterial;
                if (_mapMaterial != null)
                    _mapMaterial.SetTexture(PaletteTexId, _paletteTex);
            }
        }

        public void EnsureAssetBank(GameAssetBank bank)
        {
            if (assetBank == null)
                assetBank = bank != null ? bank : GameAssetBank.Instance;

            if (assetBank != null && _capitalBadges.Count == 0 && Application.isPlaying)
                SpawnCapitalCountryballs();
        }

        public void AttachIndexTexture(Texture2D indexTex)
        {
            if (_mapMaterial == null && worldMapRenderer != null)
                _mapMaterial = worldMapRenderer.material;

            if (_mapMaterial != null && indexTex != null)
                _mapMaterial.SetTexture(IndexTexId, indexTex);
        }

        public void SetMapMode(MapMode mode)
        {
            CurrentMode = mode;
            RefreshMapVisuals();
            RefreshLogisticsLines();
        }

        public void RefreshMapVisuals()
        {
            var world = WorldStateManager.Instance;
            if (world == null || _paletteTex == null) return;

            Color[] colors = new Color[512];
            string focusCountryId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            world.Countries.TryGetValue(focusCountryId, out var focusCountry);

            for (int i = 0; i < world.ProvinceList.Count && i < 512; i++)
            {
                var prov = world.ProvinceList[i];
                colors[i] = EvaluateProvinceColor(prov, world, focusCountry);
            }

            _paletteTex.SetPixels(colors);
            _paletteTex.Apply(false, false);

            if (_mapMaterial != null)
            {
                float strength = CurrentMode == MapMode.Terrain ? 0.30f : 0.84f;
                _mapMaterial.SetFloat(TintStrengthId, strength);
            }

            if (assetBank != null && _capitalBadges.Count > 0)
            {
                foreach (var kv in _capitalBadges)
                {
                    if (kv.Value == null || !world.Countries.TryGetValue(kv.Key, out var c)) continue;

                    bool stillOwnsCapital = !string.IsNullOrEmpty(c.Data.capital_province_id) &&
                                            world.Provinces.TryGetValue(c.Data.capital_province_id, out var capProv) &&
                                            capProv.OwnerCountryId == c.Data.id;
                    kv.Value.gameObject.SetActive(stillOwnsCapital);
                    if (!stillOwnsCapital) continue;

                    Sprite flag = assetBank.GetSprite(c.ActiveFlagKey);
                    if (flag != null) kv.Value.sprite = flag;

                    if (_capitalHatBadges.TryGetValue(kv.Key, out var hatSr) && hatSr != null)
                    {
                        var gen = GeneralManager.Instance?.GetGeneralInProvince(c.Data.capital_province_id);
                        if (gen != null)
                        {
                            Sprite hatSp = assetBank.GetSprite($"acc_hat_{gen.HatAccessory}");
                            hatSr.enabled = hatSp != null;
                            hatSr.sprite = hatSp;
                        }
                        else
                        {
                            hatSr.enabled = false;
                        }
                    }
                }
            }
        }

        private Color EvaluateProvinceColor(ProvinceRuntimeState prov, WorldStateManager world, CountryRuntimeState focus)
        {
            switch (CurrentMode)
            {
                case MapMode.Political:
                    if (world.Countries.TryGetValue(prov.OwnerCountryId, out var owner))
                        return owner.MapColor;
                    return Color.gray;

                case MapMode.Terrain:
                    return prov.Data.terrain switch
                    {
                        "Plains" => new Color(0.68f, 0.78f, 0.48f, 0.65f),
                        "Forest" => new Color(0.32f, 0.54f, 0.30f, 0.75f),
                        "Hills" => new Color(0.72f, 0.58f, 0.38f, 0.75f),
                        "Mountains" => new Color(0.50f, 0.40f, 0.34f, 0.85f),
                        "Desert" => new Color(0.90f, 0.80f, 0.45f, 0.70f),
                        "Jungle" => new Color(0.22f, 0.48f, 0.28f, 0.80f),
                        "Tundra" => new Color(0.84f, 0.88f, 0.90f, 0.70f),
                        _ => Color.white
                    };

                case MapMode.Diplomacy:
                    if (focus == null) return Color.gray;
                    if (prov.OwnerCountryId == focus.Data.id)
                        return new Color(0.20f, 0.72f, 0.34f, 0.9f);
                    if (focus.AtWarWith.Contains(prov.OwnerCountryId))
                        return new Color(0.82f, 0.20f, 0.20f, 0.9f);
                    if (focus.AlliedWith.Contains(prov.OwnerCountryId))
                        return new Color(0.25f, 0.56f, 0.86f, 0.9f);
                    if (world.Countries.TryGetValue(prov.OwnerCountryId, out var other) &&
                        other.PuppetMasterId == focus.Data.id)
                        return new Color(0.38f, 0.76f, 0.82f, 0.9f);
                    return new Color(0.72f, 0.70f, 0.64f, 0.45f);

                case MapMode.LogisticsTrade:
                    if (prov.IsSupplyBlocked)
                        return new Color(0.84f, 0.24f, 0.22f, 0.92f);
                    if (prov.IsTradeBlocked)
                        return new Color(0.86f, 0.62f, 0.20f, 0.85f);
                    if (focus != null && prov.OwnerCountryId == focus.Data.id)
                        return new Color(0.26f, 0.68f, 0.46f, 0.80f);
                    return new Color(0.76f, 0.74f, 0.68f, 0.35f);

                default:
                    return Color.white;
            }
        }

        private void HandleHoverChanged(ProvinceRuntimeState prov)
        {
            if (_mapMaterial == null || ProvinceLookup.Instance == null) return;
            _mapMaterial.SetFloat(HoverIndexId, ProvinceLookup.Instance.HoveredProvinceIndex);
        }

        private void HandleSelectionChanged(ProvinceRuntimeState prov)
        {
            if (_mapMaterial == null || ProvinceLookup.Instance == null) return;
            _mapMaterial.SetFloat(SelectedIndexId, ProvinceLookup.Instance.SelectedProvinceIndex);

            if (prov != null && GameSessionContext.Instance != null && !GameSessionContext.Instance.CampaignStarted)
            {
                GameSessionContext.Instance.PlayerCountryId = prov.OwnerCountryId;
                if (CurrentMode == MapMode.Diplomacy || CurrentMode == MapMode.LogisticsTrade)
                    RefreshMapVisuals();
            }
        }

        private void RefreshLogisticsLines()
        {

            foreach (var lr in _linePool)
            {
                if (lr != null) lr.gameObject.SetActive(false);
            }
        }

        private void DrawSegment(int index, Vector3 a, Vector3 b, Color color, float width)
        {
            while (_linePool.Count <= index)
            {
                var go = new GameObject($"LogisticsLine_{_linePool.Count}");
                if (logisticsLinesRoot != null) go.transform.SetParent(logisticsLinesRoot, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.material = new Material(Shader.Find("Sprites/Default"));
                lr.sortingOrder = 5;
                _linePool.Add(lr);
            }

            var line = _linePool[index];
            line.gameObject.SetActive(true);
            line.startWidth = width;
            line.endWidth = width;
            line.startColor = color;
            line.endColor = color;
            line.positionCount = 2;
            line.SetPosition(0, new Vector3(a.x, a.y, -0.05f));
            line.SetPosition(1, new Vector3(b.x, b.y, -0.05f));
        }

        public Vector3 GetNonOverlappingCountryballPos(ProvinceRuntimeState prov)
        {
            if (prov == null || ProvinceLookup.Instance == null) return Vector3.zero;
            if (_cityLabelBounds.TryGetValue(prov.Data.id, out var info))
            {
                return ProvinceLookup.Instance.FindCountryballPositionAvoidingLabel(
                    prov.Data.center_px,
                    prov.Data.id,
                    prov.OwnerCountryId,
                    info.Pos,
                    info.HalfWidth);
            }
            return ProvinceLookup.Instance.PixelCenterToWorld(prov.Data.center_px);
        }

        private void SpawnCapitalCountryballs()
        {
            if (_capitalBadges.Count > 0) return;
            if (assetBank == null) assetBank = GameAssetBank.Instance;
            if (assetBank == null || capitalMarkersRoot == null || WorldStateManager.Instance == null || ProvinceLookup.Instance == null)
                return;

            foreach (var c in WorldStateManager.Instance.Countries.Values)
            {
                if (string.IsNullOrEmpty(c.Data.capital_province_id)) continue;
                if (!WorldStateManager.Instance.Provinces.TryGetValue(c.Data.capital_province_id, out var capProv)) continue;

                Sprite ballSprite = assetBank != null ? assetBank.GetSprite(c.ActiveFlagKey) : null;
                if (ballSprite == null) continue;

                if (_shadowDiscSprite == null) _shadowDiscSprite = BuildShadowDiscSprite();

                var go = new GameObject($"Capital_{c.Data.id}");
                go.transform.SetParent(capitalMarkersRoot, false);
                Vector3 pos = GetNonOverlappingCountryballPos(capProv);
                go.transform.position = new Vector3(pos.x, pos.y, -0.1f);
                go.transform.localScale = Vector3.one * 0.08f;

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = ballSprite;
                sr.sortingOrder = 10;
                _capitalBadges[c.Data.id] = sr;

                var shGo = new GameObject("ShadowBase");
                shGo.transform.SetParent(go.transform, false);
                shGo.transform.localPosition = new Vector3(0f, -0.32f, 0.01f);
                shGo.transform.localScale = new Vector3(1.1f, 0.42f, 1f);
                var shSr = shGo.AddComponent<SpriteRenderer>();
                shSr.sprite = _shadowDiscSprite;
                shSr.sortingOrder = 8;

                var hatGo = new GameObject("CapitalCommanderHat");
                hatGo.transform.SetParent(go.transform, false);
                hatGo.transform.localPosition = new Vector3(0f, 0.36f, -0.02f);
                hatGo.transform.localScale = Vector3.one * 0.72f;
                var hatSr = hatGo.AddComponent<SpriteRenderer>();
                hatSr.sortingOrder = 11;
                hatSr.enabled = false;
                _capitalHatBadges[c.Data.id] = hatSr;
            }
        }

        private void SpawnMajorCityLabels()
        {
            if (_cityLabels.Count > 0 || capitalMarkersRoot == null || WorldStateManager.Instance == null || ProvinceLookup.Instance == null)
                return;

            var majorCities = new Dictionary<string, string>
            {
                { "brandenburg", "Berlin" },
                { "london", "London" },
                { "ile_de_france", "Paris" },
                { "lower_austria", "Vienna" },
                { "constantinople", "Constantinople" },
                { "st_petersburg", "St. Petersburg" },
                { "moscow", "Moscow" },
                { "warsaw", "Warsaw" },
                { "kiev", "Kiev" },
                { "lazio", "Rome" },
                { "flanders_brabant", "Brussels" },
                { "holland", "Amsterdam" },
                { "switzerland", "Bern" },
                { "belgrade", "Belgrade" },
                { "sofia", "Sofia" },
                { "wallachia", "Bucharest" },
                { "attica", "Athens" },
                { "castile", "Madrid" },
                { "lisbon", "Lisbon" },
                { "svealand", "Stockholm" },
                { "zealand", "Copenhagen" },
                { "christiania", "Oslo" },
                { "kanto", "Tokyo" },
                { "zhili", "Beijing" },
                { "delhi", "Delhi" },
                { "cairo", "Cairo" },
                { "baghdad", "Baghdad" },
                { "tehran", "Tehran" },
                { "mid_atlantic", "New York" },
                { "ontario", "Ottawa" },
                { "new_south_wales", "Sydney" },
                { "cape_colony", "Cape Town" },
                { "buenos_aires", "Buenos Aires" },
                { "rio_de_janeiro", "Rio de Janeiro" },
                { "mexico_city", "Mexico City" }
            };

            var majorHubIds = new HashSet<string>
            {
                "brandenburg", "london", "ile_de_france", "lower_austria", "constantinople",
                "st_petersburg", "moscow", "lazio", "castile", "svealand",
                "kanto", "zhili", "delhi", "cairo", "mid_atlantic",
                "ontario", "new_south_wales", "cape_colony", "buenos_aires", "rio_de_janeiro", "mexico_city"
            };

            foreach (var kv in majorCities)
            {
                if (!WorldStateManager.Instance.Provinces.TryGetValue(kv.Key, out var prov)) continue;
                bool isMajor = majorHubIds.Contains(kv.Key);
                float desiredMaxScale = isMajor ? 0.048f : 0.040f;

                if (_cityDotSprite == null) _cityDotSprite = BuildCityDotSprite();

                var go = new GameObject($"CityLabel_{kv.Value}");
                go.transform.SetParent(capitalMarkersRoot, false);
                go.transform.localScale = Vector3.one * desiredMaxScale;

                var tmp = go.AddComponent<TextMeshPro>();
                tmp.text = kv.Value;
                tmp.fontSize = isMajor ? 10.5f : 8.5f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.98f, 0.94f, 0.82f, 0.94f);
                tmp.outlineWidth = 0.25f;
                tmp.outlineColor = new Color32(24, 18, 12, 235);
                tmp.sortingOrder = 14;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;

                Vector2 prefSize = tmp.GetPreferredValues(kv.Value);
                float desiredHalfW = Mathf.Max(0.06f, prefSize.x * desiredMaxScale * 0.5f);
                ProvinceLookup.Instance.FindCountrySafeLabelPlacement(
                    prov.Data.center_px,
                    prov.OwnerCountryId,
                    desiredHalfW,
                    out Vector3 safePos,
                    out float safeWidthWorld);

                go.transform.position = new Vector3(safePos.x, safePos.y, -0.14f);

                float maxFitScale = prefSize.x > 0.01f
                    ? Mathf.Clamp((safeWidthWorld * 0.94f) / prefSize.x, 0.022f, desiredMaxScale)
                    : desiredMaxScale;
                go.transform.localScale = Vector3.one * maxFitScale;

                float actualHalfW = Mathf.Max(0.06f, prefSize.x * maxFitScale * 0.5f);
                _cityLabelBounds[kv.Key] = (new Vector3(safePos.x, safePos.y, 0f), actualHalfW);

                float maxVisibleOrtho = isMajor ? 5.6f : 3.6f;

                var dotGo = new GameObject("CityDot");
                dotGo.transform.SetParent(go.transform, false);
                dotGo.transform.localPosition = new Vector3(0f, 0.78f, 0f);
                dotGo.transform.localScale = Vector3.one * (isMajor ? 4.2f : 3.4f);
                var dotSr = dotGo.AddComponent<SpriteRenderer>();
                dotSr.sprite = _cityDotSprite;
                dotSr.sortingOrder = 14;

                _cityLabels.Add((tmp, isMajor, maxFitScale, maxVisibleOrtho));
            }
        }

        private static Sprite BuildShadowDiscSprite()
        {
            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(1f - d * d) * 140f);
                    px[y * s + x] = new Color32(18, 14, 10, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildCityDotSprite()
        {
            const int s = 16;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    if (d <= 4.6f) px[y * s + x] = new Color32(255, 255, 255, 255);
                    else if (d <= 6.5f) px[y * s + x] = new Color32(24, 20, 16, 235);
                    else px[y * s + x] = new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
