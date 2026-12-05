using System.Collections.Generic;
using UnityEngine;
using WW1GrandStrategy.Core;
using WW1GrandStrategy.Simulation;

namespace WW1GrandStrategy.Map
{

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
        private readonly Dictionary<string, SpriteRenderer> _trenchRenderers = new();
        private readonly List<LineRenderer> _targetLines = new();
        private readonly List<LineRenderer> _reinforceLines = new();
        private Sprite[] _trenchLevelSprites;
        private Sprite _shadowDiscSprite;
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

            float scale = Mathf.Clamp(_mainCam.orthographicSize * 0.013f, 0.032f, 0.068f);
            foreach (var go in _garrisonIcons.Values)
            {
                if (go != null && go.activeSelf)
                    go.transform.localScale = Vector3.one * scale;
            }

            float trenchScale = Mathf.Clamp(_mainCam.orthographicSize * 0.056f, 0.12f, 0.28f);
            foreach (var sr in _trenchRenderers.Values)
            {
                if (sr != null && sr.gameObject.activeSelf)
                    sr.transform.localScale = Vector3.one * trenchScale;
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
                RefreshTrenchMarker(prov, lookup);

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
            Vector3 pos = MapModeRenderer.Instance != null
                ? MapModeRenderer.Instance.GetNonOverlappingCountryballPos(prov)
                : lookup.PixelCenterToWorld(prov.Data.center_px);
            go.transform.position = new Vector3(pos.x, pos.y, -0.12f);

            ballSr = go.AddComponent<SpriteRenderer>();
            ballSr.sortingOrder = 9;

            if (_shadowDiscSprite == null) _shadowDiscSprite = BuildGarrisonShadowSprite();
            var shGo = new GameObject("GarrisonShadow");
            shGo.transform.SetParent(go.transform, false);
            shGo.transform.localPosition = new Vector3(0f, -0.32f, 0.01f);
            shGo.transform.localScale = new Vector3(1.1f, 0.42f, 1f);
            var shSr = shGo.AddComponent<SpriteRenderer>();
            shSr.sprite = _shadowDiscSprite;
            shSr.sortingOrder = 8;

            var hatGo = new GameObject("CommanderHat");
            hatGo.transform.SetParent(go.transform, false);
            hatGo.transform.localPosition = new Vector3(0f, 0.36f, -0.02f);
            hatGo.transform.localScale = Vector3.one * 0.72f;
            hatSr = hatGo.AddComponent<SpriteRenderer>();
            hatSr.sortingOrder = 11;
            hatSr.enabled = false;

            return go;
        }

        private void RefreshTrenchMarker(ProvinceRuntimeState prov, ProvinceLookup lookup)
        {
            if (prov.TrenchLevel <= 0)
            {
                if (_trenchRenderers.TryGetValue(prov.Data.id, out var existing))
                    existing.gameObject.SetActive(false);
                return;
            }

            EnsureTrenchSpritesBuilt();

            if (!_trenchRenderers.TryGetValue(prov.Data.id, out var sr))
            {
                var go = new GameObject($"TrenchIcon_{prov.Data.id}");
                go.transform.SetParent(markersRoot, false);
                sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 7;
                _trenchRenderers[prov.Data.id] = sr;
            }

            Vector3 center = lookup.PixelCenterToWorld(prov.Data.center_px);
            Vector2 facing = ComputeTrenchFacingDirection(prov, WorldStateManager.Instance, lookup);
            Vector3 trenchPos = new Vector3(center.x + facing.x * 0.15f, center.y + facing.y * 0.15f, -0.09f);
            sr.transform.position = trenchPos;

            float angleDeg = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg - 90f;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);

            int spriteIdx = Mathf.Clamp(prov.TrenchLevel - 1, 0, _trenchLevelSprites.Length - 1);
            sr.sprite = _trenchLevelSprites[spriteIdx];
            sr.gameObject.SetActive(true);
        }

        private static Vector2 ComputeTrenchFacingDirection(ProvinceRuntimeState prov, WorldStateManager world, ProvinceLookup lookup)
        {
            if (world == null || lookup == null) return Vector2.right;

            Vector3 myPos = lookup.PixelCenterToWorld(prov.Data.center_px);
            world.Countries.TryGetValue(prov.OwnerCountryId, out var owner);

            Vector2 warSum = Vector2.zero;
            Vector2 foreignSum = Vector2.zero;
            Vector2 ownSum = Vector2.zero;

            foreach (var adjId in prov.Data.adjacent_provinces)
            {
                if (!world.Provinces.TryGetValue(adjId, out var adj)) continue;
                Vector3 adjPos = lookup.PixelCenterToWorld(adj.Data.center_px);
                Vector2 delta = new Vector2(adjPos.x - myPos.x, adjPos.y - myPos.y);
                if (Mathf.Abs(delta.x) > lookup.WorldWidth * 0.5f || delta.sqrMagnitude < 0.0001f) continue;

                Vector2 dir = delta.normalized;
                if (owner != null && owner.AtWarWith.Contains(adj.OwnerCountryId))
                    warSum += dir;
                else if (adj.OwnerCountryId != prov.OwnerCountryId)
                    foreignSum += dir;
                else
                    ownSum += dir;
            }

            if (warSum.sqrMagnitude > 0.01f) return warSum.normalized;

            if (foreignSum.sqrMagnitude > 0.01f) return foreignSum.normalized;

            if (owner != null && !string.IsNullOrEmpty(owner.Data.capital_province_id) &&
                owner.Data.capital_province_id != prov.Data.id &&
                world.Provinces.TryGetValue(owner.Data.capital_province_id, out var cap))
            {
                Vector3 capPos = lookup.PixelCenterToWorld(cap.Data.center_px);
                Vector2 awayFromCap = new Vector2(myPos.x - capPos.x, myPos.y - capPos.y);
                if (awayFromCap.sqrMagnitude > 0.01f) return awayFromCap.normalized;
            }
            if (ownSum.sqrMagnitude > 0.01f) return (-ownSum).normalized;
            return Vector2.right;
        }

        private void EnsureTrenchSpritesBuilt()
        {
            if (_trenchLevelSprites != null) return;
            _trenchLevelSprites = new Sprite[3];
            for (int lvl = 1; lvl <= 3; lvl++)
            {
                _trenchLevelSprites[lvl - 1] = BuildProceduralTrenchSprite(lvl);
            }
        }

        private static Sprite BuildProceduralTrenchSprite(int level)
        {
            const int w = 96;
            const int h = 56;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[w * h];
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            void SetPx(int x, int y, Color32 c)
            {
                if (x >= 0 && x < w && y >= 0 && y < h) pixels[y * w + x] = c;
            }

            void BlendPx(int x, int y, Color32 c)
            {
                if (x < 0 || x >= w || y < 0 || y >= h) return;
                Color32 dst = pixels[y * w + x];
                float a = c.a / 255f;
                float ia = 1f - a;
                byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * a + dst.r * ia), 0, 255);
                byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * a + dst.g * ia), 0, 255);
                byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * a + dst.b * ia), 0, 255);
                byte outA = (byte)Mathf.Clamp(Mathf.RoundToInt((a + (dst.a / 255f) * ia) * 255f), 0, 255);
                pixels[y * w + x] = new Color32(r, g, b, outA);
            }

            void FillDisk(int cx, int cy, float rad, Color32 c)
            {
                int r = Mathf.CeilToInt(rad);
                float r2 = rad * rad;
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (dx * dx + dy * dy <= r2) SetPx(cx + dx, cy + dy, c);
                    }
                }
            }

            void FillRect(int x0, int y0, int x1, int y1, Color32 c)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        SetPx(x, y, c);
            }

            void DrawLine(int x0, int y0, int x1, int y1, Color32 c)
            {
                int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
                if (steps == 0) { SetPx(x0, y0, c); return; }
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    SetPx(Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), c);
                }
            }

            Color32 shadow = new Color32(18, 14, 10, 115);
            Color32 mudOuter = level >= 3 ? new Color32(82, 78, 72, 255) : new Color32(108, 82, 54, 255);
            Color32 ditchDark = level >= 3 ? new Color32(36, 36, 38, 255) : new Color32(52, 34, 20, 255);
            Color32 duckboard = new Color32(132, 98, 62, 255);
            Color32 sandbag = new Color32(198, 174, 126, 255);
            Color32 sandbagShade = new Color32(142, 118, 78, 255);
            Color32 concrete = new Color32(154, 158, 152, 255);
            Color32 concreteLight = new Color32(196, 200, 192, 255);
            Color32 concreteDark = new Color32(88, 92, 88, 255);
            Color32 steel = new Color32(54, 58, 62, 255);
            Color32 brass = new Color32(204, 168, 82, 255);
            Color32 wireSilver = new Color32(226, 232, 236, 245);
            Color32 wirePost = new Color32(72, 62, 52, 255);

            int startX = level == 1 ? 14 : (level == 2 ? 9 : 6);
            int endX = w - 1 - startX;
            int baseY = level == 1 ? 20 : (level == 2 ? 17 : 15);
            int halfThick = level == 1 ? 5 : (level == 2 ? 6 : 7);

            int ArcY(int x)
            {
                float nx = (x - w * 0.5f) / (w * 0.44f);
                float bow = (1f - Mathf.Clamp01(nx * nx)) * (level == 1 ? 7f : 9f);

                float zig = level < 3 ? (((x / 10) % 2 == 0) ? 1.5f : -0.5f) : 0f;
                return Mathf.RoundToInt(baseY + bow + zig);
            }

            for (int x = startX - 2; x <= endX + 2; x++)
            {
                int cy = ArcY(x);
                for (int dy = -halfThick - 3; dy <= halfThick + 2; dy++)
                    BlendPx(x, cy + dy - 2, shadow);
            }

            for (int x = startX; x <= endX; x++)
            {
                int cy = ArcY(x);
                for (int dy = -halfThick; dy <= halfThick; dy++)
                {
                    int y = cy + dy;
                    if (Mathf.Abs(dy) <= (level == 1 ? 2 : 3))
                    {
                        bool isPlank = (x % 4 == 0) && Mathf.Abs(dy) <= 1;
                        SetPx(x, y, isPlank ? duckboard : ditchDark);
                    }
                    else if (dy > 0)
                    {

                        SetPx(x, y, level >= 3 ? concrete : mudOuter);
                    }
                    else
                    {
                        SetPx(x, y, level >= 3 ? concreteDark : mudOuter);
                    }
                }
            }

            if (level <= 2)
            {
                for (int bx = startX + 3; bx <= endX - 3; bx += 7)
                {
                    int by = ArcY(bx) + halfThick + 1;
                    FillRect(bx - 2, by - 1, bx + 2, by + 1, sandbagShade);
                    FillRect(bx - 2, by, bx + 1, by + 1, sandbag);
                }
            }
            else
            {
                for (int x = startX; x <= endX; x++)
                {
                    int topY = ArcY(x) + halfThick;
                    SetPx(x, topY, concreteLight);
                    SetPx(x, topY - 1, concrete);
                }
            }

            if (level == 1)
            {

                int cx = w / 2;
                int cy = ArcY(cx) + halfThick + 1;
                FillDisk(cx, cy, 4.5f, sandbagShade);
                FillDisk(cx, cy, 3.2f, sandbag);
                FillDisk(cx, cy - 1, 1.8f, ditchDark);
            }
            else if (level == 2)
            {

                int[] nestXs = { 26, w - 27 };
                foreach (int nx in nestXs)
                {
                    int ny = ArcY(nx) + 4;
                    FillDisk(nx, ny, 7.2f, sandbagShade);
                    FillDisk(nx, ny, 5.8f, sandbag);
                    FillDisk(nx, ny - 1, 3.3f, ditchDark);

                    FillRect(nx - 1, ny + 1, nx + 1, ny + 9, steel);
                    SetPx(nx, ny + 9, wireSilver);
                }

                for (int wx = startX + 2; wx <= endX - 2; wx += 9)
                {
                    int wy = ArcY(wx) + halfThick + 9;
                    DrawLine(wx - 3, wy - 3, wx + 3, wy + 3, wireSilver);
                    DrawLine(wx - 3, wy + 3, wx + 3, wy - 3, wireSilver);
                    SetPx(wx, wy, wirePost);
                    if (wx + 9 <= endX - 2)
                        DrawLine(wx, wy, wx + 9, ArcY(wx + 9) + halfThick + 9, wireSilver);
                }
            }
            else
            {

                int cx = w / 2;
                int cy = ArcY(cx) + 4;

                FillRect(cx - 14, cy - 8, cx + 14, cy + 7, shadow);

                FillRect(cx - 12, cy - 6, cx + 12, cy + 8, concreteDark);
                FillRect(cx - 11, cy - 5, cx + 11, cy + 7, concrete);
                FillRect(cx - 9, cy - 3, cx + 9, cy + 5, concreteLight);

                FillRect(cx - 7, cy + 5, cx + 7, cy + 7, steel);
                FillRect(cx - 2, cy + 5, cx + 2, cy + 13, steel);
                FillRect(cx - 1, cy + 6, cx + 1, cy + 12, brass);

                int[] cupolaXs = { 21, w - 22 };
                foreach (int bx in cupolaXs)
                {
                    int by = ArcY(bx) + 3;
                    FillDisk(bx, by, 7.5f, concreteDark);
                    FillDisk(bx, by, 6.0f, concrete);
                    FillDisk(bx, by + 1, 3.8f, concreteLight);
                    FillRect(bx - 1, by + 2, bx + 1, by + 10, steel);
                }

                for (int wx = startX + 2; wx <= endX - 2; wx += 8)
                {
                    int wy = ArcY(wx) + halfThick + 12;

                    FillRect(wx - 2, wy - 2, wx + 2, wy + 1, concreteDark);
                    FillRect(wx - 1, wy - 1, wx + 1, wy + 1, concreteLight);

                    int wireY = wy + 4;
                    DrawLine(wx - 3, wireY - 2, wx + 3, wireY + 2, wireSilver);
                    DrawLine(wx - 3, wireY + 2, wx + 3, wireY - 2, wireSilver);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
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

        public void ShowReinforcementLines(ProvinceRuntimeState target, List<ProvinceRuntimeState> reinforcers)
        {
            ClearReinforcementLines();
            if (target == null || reinforcers == null || ProvinceLookup.Instance == null) return;

            var lookup = ProvinceLookup.Instance;
            Vector3 toPos = lookup.PixelCenterToWorld(target.Data.center_px);
            Color greenCol = new Color(0.18f, 0.85f, 0.36f, 0.95f);

            int idx = 0;
            foreach (var src in reinforcers)
            {
                if (src == null) continue;
                Vector3 fromPos = lookup.PixelCenterToWorld(src.Data.center_px);
                if (Mathf.Abs(toPos.x - fromPos.x) > lookup.WorldWidth * 0.5f) continue;

                while (_reinforceLines.Count <= idx)
                {
                    var go = new GameObject($"ReinforceLine_{_reinforceLines.Count}");
                    if (targetLinesRoot != null) go.transform.SetParent(targetLinesRoot, false);
                    var lr = go.AddComponent<LineRenderer>();
                    lr.useWorldSpace = true;
                    lr.material = new Material(Shader.Find("Sprites/Default"));
                    lr.sortingOrder = 13;
                    _reinforceLines.Add(lr);
                }

                var line = _reinforceLines[idx++];
                line.gameObject.SetActive(true);
                line.startWidth = 0.06f;
                line.endWidth = 0.032f;
                line.startColor = greenCol;
                line.endColor = greenCol;
                line.positionCount = 2;
                line.SetPosition(0, new Vector3(fromPos.x, fromPos.y, -0.09f));
                line.SetPosition(1, new Vector3(toPos.x, toPos.y, -0.09f));
            }
        }

        public void ClearReinforcementLines()
        {
            foreach (var lr in _reinforceLines)
                if (lr != null) lr.gameObject.SetActive(false);
        }

        private static Sprite BuildGarrisonShadowSprite()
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
