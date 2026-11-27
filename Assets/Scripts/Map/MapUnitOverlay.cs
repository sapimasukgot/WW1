using System.Collections.Generic;
using UnityEngine;
using WW1GrandStrategy.Core;
using WW1GrandStrategy.Simulation;

namespace WW1GrandStrategy.Map
{
    /// <summary>
    /// Merender ikon Countryball garnisun di atas provinsi (tanpa angka mengambang di peta),
    /// aksesoris topi komandan jika ada jenderal bertugas, serta garis target saat bergerak/menyerang.
    /// Detail pasukan & letnan pemimpin garnisun ditampilkan di panel saat provinsi ditekan.
    /// </summary>
    public class MapUnitOverlay : MonoBehaviour
    {
        public static MapUnitOverlay Instance { get; private set; }

        [SerializeField] private Transform markersRoot;
        [SerializeField] private Transform targetLinesRoot;
        [SerializeField] private GameAssetBank assetBank;

        public ProvinceRuntimeState TargetingSource { get; private set; }
        public bool IsTargeting => TargetingSource != null;

        private readonly Dictionary<string, GameObject> _garrisonIcons = new();
        private readonly Dictionary<string, SpriteRenderer> _ballRenderers = new();
        private readonly Dictionary<string, SpriteRenderer> _hatRenderers = new();
        private readonly List<LineRenderer> _targetLines = new();
        private Camera _mainCam;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            _mainCam = Camera.main;
        }

        private void OnDestroy()
        {
            if (WorldStateManager.Instance != null)
                WorldStateManager.Instance.OnWorldStateChanged -= RefreshUnitMarkers;
            if (GeneralManager.Instance != null)
                GeneralManager.Instance.OnGeneralsChanged -= RefreshUnitMarkers;
            if (Instance == this) Instance = null;
        }

        public void Initialize(Transform badgesRoot, Transform linesRoot, GameAssetBank bank)
        {
            if (badgesRoot != null) markersRoot = badgesRoot;
            if (linesRoot != null) targetLinesRoot = linesRoot;
            if (bank != null) assetBank = bank;
        }

        private void Start()
        {
            if (assetBank == null) assetBank = GameAssetBank.Instance;

            if (markersRoot == null)
            {
                var go = new GameObject("UnitTroopBadges");
                go.transform.SetParent(transform, false);
                markersRoot = go.transform;
            }
            if (targetLinesRoot == null)
            {
                var go = new GameObject("TargetingLines");
                go.transform.SetParent(transform, false);
                targetLinesRoot = go.transform;
            }

            if (WorldStateManager.Instance != null)
                WorldStateManager.Instance.OnWorldStateChanged += RefreshUnitMarkers;
            if (GeneralManager.Instance != null)
                GeneralManager.Instance.OnGeneralsChanged += RefreshUnitMarkers;

            RefreshUnitMarkers();
        }

        private void LateUpdate()
        {
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null || markersRoot == null) return;

            bool show = GameSessionContext.Instance != null && GameSessionContext.Instance.CampaignStarted;
            if (markersRoot.gameObject.activeSelf != show)
            {
                markersRoot.gameObject.SetActive(show);
                if (show) RefreshUnitMarkers();
            }
            if (!show) return;

            if (_garrisonIcons.Count == 0)
                RefreshUnitMarkers();

            // Ukuran ikon Countryball garnisun mengikuti zoom agar tetap bersih di peta
            float scale = Mathf.Clamp(_mainCam.orthographicSize * 0.028f, 0.06f, 0.14f);
            foreach (var go in _garrisonIcons.Values)
            {
                if (go != null && go.activeSelf)
                    go.transform.localScale = Vector3.one * scale;
            }
        }

        public void BeginTargetingFrom(ProvinceRuntimeState source)
        {
            TargetingSource = source;
            RefreshTargetLines();
        }

        public void CancelTargeting()
        {
            if (TargetingSource == null) return;
            TargetingSource = null;
            RefreshTargetLines();
        }

        public void RefreshUnitMarkers()
        {
            if (assetBank == null) assetBank = GameAssetBank.Instance;
            var world = WorldStateManager.Instance;
            var lookup = ProvinceLookup.Instance;
            if (world == null || lookup == null || markersRoot == null || assetBank == null) return;

            string playerCid = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            world.Countries.TryGetValue(playerCid, out var playerCountry);

            foreach (var prov in world.ProvinceList)
            {
                bool relevant = ShouldDisplayGarrisonIcon(prov, world, playerCid, playerCountry);
                if (!relevant)
                {
                    if (_garrisonIcons.TryGetValue(prov.Data.id, out var existing))
                        existing.SetActive(false);
                    continue;
                }

                if (!_garrisonIcons.TryGetValue(prov.Data.id, out var iconGo))
                {
                    iconGo = CreateCountryballIconObject(prov, lookup, out var ballSr, out var hatSr);
                    _garrisonIcons[prov.Data.id] = iconGo;
                    _ballRenderers[prov.Data.id] = ballSr;
                    _hatRenderers[prov.Data.id] = hatSr;
                }

                iconGo.SetActive(true);

                if (_ballRenderers.TryGetValue(prov.Data.id, out var bSr) &&
                    world.Countries.TryGetValue(prov.OwnerCountryId, out var owner))
                {
                    bSr.sprite = assetBank.GetSprite(owner.ActiveFlagKey);
                    bSr.color = prov.IsNavalBlockaded ? new Color(0.85f, 0.65f, 0.65f, 1f) : Color.white;
                }

                if (_hatRenderers.TryGetValue(prov.Data.id, out var hSr))
                {
                    GeneralRuntimeState gen = GeneralManager.Instance?.GetGeneralInProvince(prov.Data.id);
                    if (gen != null)
                    {
                        string hatKey = $"acc_hat_{gen.HatAccessory}";
                        Sprite hatSprite = assetBank.GetSprite(hatKey);
                        hSr.enabled = hatSprite != null;
                        hSr.sprite = hatSprite;
                    }
                    else
                    {
                        hSr.enabled = false;
                    }
                }
            }

            if (IsTargeting) RefreshTargetLines();
        }

        private bool ShouldDisplayGarrisonIcon(ProvinceRuntimeState prov, WorldStateManager world, string playerCid, CountryRuntimeState playerCountry)
        {
            if (prov.Troops <= 0) return false;

            // Ibu kota yang masih dimiliki pemilik asalnya sudah memiliki badge Capital_* dari MapModeRenderer
            if (world.Countries.TryGetValue(prov.OwnerCountryId, out var owner) &&
                owner.Data.capital_province_id == prov.Data.id)
                return false;

            if (prov.OwnerCountryId == playerCid) return true;
            if (prov.OwnerCountryId == "REB") return true;
            if (!string.IsNullOrEmpty(prov.AssignedGeneralId)) return true;
            if (prov.IsNavalBlockaded) return true;
            if (playerCountry != null && playerCountry.AtWarWith.Contains(prov.OwnerCountryId)) return true;

            foreach (var adjId in prov.Data.adjacent_provinces)
            {
                if (world.Provinces.TryGetValue(adjId, out var adj) && adj.OwnerCountryId == playerCid)
                    return true;
            }
            return false;
        }

        private GameObject CreateCountryballIconObject(ProvinceRuntimeState prov, ProvinceLookup lookup,
            out SpriteRenderer ballSr, out SpriteRenderer hatSr)
        {
            var go = new GameObject($"GarrisonBall_{prov.Data.id}");
            go.transform.SetParent(markersRoot, false);
            Vector3 pos = lookup.PixelCenterToWorld(prov.Data.center_px);
            go.transform.position = new Vector3(pos.x, pos.y, -0.12f);

            ballSr = go.AddComponent<SpriteRenderer>();
            ballSr.sortingOrder = 9;

            var hatGo = new GameObject("CommanderHat");
            hatGo.transform.SetParent(go.transform, false);
            hatGo.transform.localPosition = new Vector3(0f, 0.36f, -0.02f);
            hatGo.transform.localScale = Vector3.one * 0.72f;
            hatSr = hatGo.AddComponent<SpriteRenderer>();
            hatSr.sortingOrder = 11;
            hatSr.enabled = false;

            return go;
        }

        private void RefreshTargetLines()
        {
            foreach (var lr in _targetLines)
            {
                if (lr != null) lr.gameObject.SetActive(false);
            }

            if (TargetingSource == null || WorldStateManager.Instance == null || ProvinceLookup.Instance == null)
                return;

            var world = WorldStateManager.Instance;
            var lookup = ProvinceLookup.Instance;
            Vector3 fromPos = lookup.PixelCenterToWorld(TargetingSource.Data.center_px);
            int idx = 0;

            void AddTargets(IEnumerable<string> targetIds, bool isSea)
            {
                foreach (var tid in targetIds)
                {
                    if (!world.Provinces.TryGetValue(tid, out var dest)) continue;
                    Vector3 toPos = lookup.PixelCenterToWorld(dest.Data.center_px);
                    if (Mathf.Abs(toPos.x - fromPos.x) > lookup.WorldWidth * 0.5f) continue;

                    Color col;
                    if (dest.OwnerCountryId == TargetingSource.OwnerCountryId)
                        col = new Color(0.28f, 0.78f, 0.42f, 0.9f);
                    else if (ArmyManager.Instance != null && ArmyManager.Instance.IsHostileTarget(TargetingSource.OwnerCountryId, dest))
                        col = new Color(0.88f, 0.22f, 0.20f, 0.95f);
                    else
                        col = new Color(0.82f, 0.72f, 0.35f, 0.65f);

                    DrawTargetLine(idx++, fromPos, toPos, col, isSea ? 0.03f : 0.05f);
                }
            }

            AddTargets(TargetingSource.Data.adjacent_provinces, false);
            if (!TargetingSource.IsNavalBlockaded)
                AddTargets(TargetingSource.Data.sea_adjacent_provinces, true);
        }

        private void DrawTargetLine(int idx, Vector3 a, Vector3 b, Color color, float width)
        {
            while (_targetLines.Count <= idx)
            {
                var go = new GameObject($"TargetLine_{_targetLines.Count}");
                go.transform.SetParent(targetLinesRoot, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.material = new Material(Shader.Find("Sprites/Default"));
                lr.sortingOrder = 12;
                _targetLines.Add(lr);
            }

            var line = _targetLines[idx];
            line.gameObject.SetActive(true);
            line.startWidth = width;
            line.endWidth = width * 0.6f;
            line.startColor = color;
            line.endColor = color;
            line.positionCount = 2;
            line.SetPosition(0, new Vector3(a.x, a.y, -0.08f));
            line.SetPosition(1, new Vector3(b.x, b.y, -0.08f));
        }
    }
}
