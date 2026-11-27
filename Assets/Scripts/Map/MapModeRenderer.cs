using System.Collections.Generic;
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

    /// <summary>
    /// Mengendalikan pewarnaan 290+ provinsi di GPU lewat shader WorldMapOverlay
    /// dan merender garis jalur Trade Routes / Supply Routes pada mode LogisticsTrade.
    /// </summary>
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

            SpawnCapitalCountryballs();
            RefreshMapVisuals();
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
                        return new Color(0.20f, 0.72f, 0.34f, 0.9f); // Milik sendiri
                    if (focus.AtWarWith.Contains(prov.OwnerCountryId))
                        return new Color(0.82f, 0.20f, 0.20f, 0.9f); // Musuh perang
                    if (focus.AlliedWith.Contains(prov.OwnerCountryId))
                        return new Color(0.25f, 0.56f, 0.86f, 0.9f); // Sekutu
                    if (world.Countries.TryGetValue(prov.OwnerCountryId, out var other) &&
                        other.PuppetMasterId == focus.Data.id)
                        return new Color(0.38f, 0.76f, 0.82f, 0.9f); // Puppet
                    return new Color(0.72f, 0.70f, 0.64f, 0.45f); // Netral

                case MapMode.LogisticsTrade:
                    if (prov.IsSupplyBlocked)
                        return new Color(0.84f, 0.24f, 0.22f, 0.92f); // Putus suplai
                    if (prov.IsTradeBlocked)
                        return new Color(0.86f, 0.62f, 0.20f, 0.85f); // Trade terblokade
                    if (focus != null && prov.OwnerCountryId == focus.Data.id)
                        return new Color(0.26f, 0.68f, 0.46f, 0.80f); // Suplai lancar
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

            // Saat fase pemilihan negara, klik provinsi ikut mengganti negara yang disorot
            if (prov != null && GameSessionContext.Instance != null && !GameSessionContext.Instance.CampaignStarted)
            {
                GameSessionContext.Instance.PlayerCountryId = prov.OwnerCountryId;
                if (CurrentMode == MapMode.Diplomacy || CurrentMode == MapMode.LogisticsTrade)
                    RefreshMapVisuals();
            }
        }

        private void RefreshLogisticsLines()
        {
            // Trade routes & supply tidak digambar sebagai garis eksplisit agar peta tetap bersih.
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

                var go = new GameObject($"Capital_{c.Data.id}");
                go.transform.SetParent(capitalMarkersRoot, false);
                Vector3 pos = ProvinceLookup.Instance.PixelCenterToWorld(capProv.Data.center_px);
                go.transform.position = new Vector3(pos.x, pos.y, -0.1f);
                go.transform.localScale = Vector3.one * 0.14f;

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = ballSprite;
                sr.sortingOrder = 10;
                _capitalBadges[c.Data.id] = sr;
            }
        }
    }
}
