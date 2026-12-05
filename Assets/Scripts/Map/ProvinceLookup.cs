using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using WW1GrandStrategy.Core;
using WW1GrandStrategy.Simulation;

namespace WW1GrandStrategy.Map
{

    public class ProvinceLookup : MonoBehaviour
    {
        public static ProvinceLookup Instance { get; private set; }

        [Header("Map References")]
        [SerializeField] private Texture2D provinceLookupTexture;
        [SerializeField] private SpriteRenderer worldMapRenderer;

        public int MapWidth { get; private set; } = 4096;
        public int MapHeight { get; private set; } = 2048;
        public float WorldWidth => MapWidth / 100f;
        public float WorldHeight => MapHeight / 100f;

        public Texture2D IndexTexture { get; private set; }
        public int HoveredProvinceIndex { get; private set; } = -1;
        public int SelectedProvinceIndex { get; private set; } = -1;
        public ProvinceRuntimeState SelectedProvince { get; private set; }

        public event Action<ProvinceRuntimeState> OnProvinceHovered;
        public event Action<ProvinceRuntimeState> OnProvinceSelected;

        private int[] _pixelToProvinceIndex;
        private Camera _mainCam;
        private Vector2 _leftPressPos;
        private bool _leftPressStartedValid;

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
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            WorldStateManager.Instance?.EnsureInitialized();
            BuildLookupBuffers();
        }

        public void AssignAssets(Texture2D lookupTex, SpriteRenderer mapRenderer)
        {
            provinceLookupTexture = lookupTex;
            worldMapRenderer = mapRenderer;
        }

        public void BuildLookupBuffers()
        {
            if (provinceLookupTexture == null || GameDataLoader.Instance == null)
            {
                Debug.LogWarning("[ProvinceLookup] ProvinceMap.png atau GameDataLoader belum tersedia.");
                return;
            }

            MapWidth = provinceLookupTexture.width;
            MapHeight = provinceLookupTexture.height;

            var world = WorldStateManager.Instance;
            var rgbToIdx = new Dictionary<int, int>();
            for (int i = 0; i < world.ProvinceList.Count; i++)
            {
                var p = world.ProvinceList[i].Data;
                if (p.rgb_color != null && p.rgb_color.Length == 3)
                {
                    int key = GameDataLoader.PackRgb(p.rgb_color[0], p.rgb_color[1], p.rgb_color[2]);
                    rgbToIdx[key] = i;
                }
            }

            Color32[] srcPixels = provinceLookupTexture.GetPixels32();
            int len = srcPixels.Length;
            _pixelToProvinceIndex = new int[len];
            Color32[] indexEncoded = new Color32[len];

            for (int i = 0; i < len; i++)
            {
                Color32 c = srcPixels[i];
                if (c.r == 0 && c.g == 0 && c.b == 0)
                {
                    _pixelToProvinceIndex[i] = -1;
                    indexEncoded[i] = new Color32(0, 0, 0, 255);
                    continue;
                }

                int key = GameDataLoader.PackRgb(c.r, c.g, c.b);
                if (rgbToIdx.TryGetValue(key, out int provIdx))
                {
                    _pixelToProvinceIndex[i] = provIdx;
                    indexEncoded[i] = new Color32((byte)(provIdx & 0xFF), (byte)(provIdx >> 8), 255, 255);
                }
                else
                {
                    _pixelToProvinceIndex[i] = -1;
                    indexEncoded[i] = new Color32(0, 0, 0, 255);
                }
            }

            IndexTexture = new Texture2D(MapWidth, MapHeight, TextureFormat.RGBA32, false, true)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            IndexTexture.SetPixels32(indexEncoded);
            IndexTexture.Apply(false, true);

            if (MapModeRenderer.Instance != null)
            {
                MapModeRenderer.Instance.AttachIndexTexture(IndexTexture);
            }

            Debug.Log($"[ProvinceLookup] Lookup buffer {MapWidth}x{MapHeight} selesai dibangun untuk {world.ProvinceList.Count} provinsi.");
        }

        private void Update()
        {
            if (_pixelToProvinceIndex == null || _mainCam == null) return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && SelectedProvinceIndex != -1)
            {
                DeselectProvince();
            }

            var mouse = Mouse.current;
            if (mouse == null) return;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                if (mouse.leftButton.wasPressedThisFrame) _leftPressStartedValid = false;
                if (HoveredProvinceIndex != -1)
                {
                    HoveredProvinceIndex = -1;
                    OnProvinceHovered?.Invoke(null);
                }
                return;
            }

            Vector2 screenPos = mouse.position.ReadValue();
            int idx = GetProvinceIndexAtScreenPos(screenPos);

            if (idx != HoveredProvinceIndex)
            {
                HoveredProvinceIndex = idx;
                var world = WorldStateManager.Instance;
                var prov = (world != null && idx >= 0 && idx < world.ProvinceList.Count) ? world.ProvinceList[idx] : null;
                OnProvinceHovered?.Invoke(prov);
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                _leftPressStartedValid = true;
                _leftPressPos = screenPos;
            }

            if (mouse.leftButton.wasReleasedThisFrame && _leftPressStartedValid)
            {
                _leftPressStartedValid = false;
                if (Vector2.Distance(screenPos, _leftPressPos) <= 8f)
                {
                    if (idx < 0 || idx == SelectedProvinceIndex)
                        DeselectProvince();
                    else
                        SelectProvinceByIndex(idx);
                }
            }
        }

        public void DeselectProvince()
        {
            MapUnitOverlay.Instance?.CancelTargeting();
            if (SelectedProvinceIndex == -1 && SelectedProvince == null) return;
            SelectedProvinceIndex = -1;
            SelectedProvince = null;
            OnProvinceSelected?.Invoke(null);
        }

        public void SelectProvinceByIndex(int idx)
        {
            var world = WorldStateManager.Instance;
            if (world == null || idx < 0 || idx >= world.ProvinceList.Count) return;

            SelectedProvinceIndex = idx;
            SelectedProvince = world.ProvinceList[idx];
            OnProvinceSelected?.Invoke(SelectedProvince);
        }

        public void SelectProvinceById(string provinceId)
        {
            var world = WorldStateManager.Instance;
            if (world == null) return;
            for (int i = 0; i < world.ProvinceList.Count; i++)
            {
                if (world.ProvinceList[i].Data.id == provinceId)
                {
                    SelectProvinceByIndex(i);
                    return;
                }
            }
        }

        public int GetProvinceIndexAtScreenPos(Vector2 screenPos)
        {
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null) return -1;

            Vector3 worldPos = _mainCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -_mainCam.transform.position.z));
            float u, v;
            if (worldMapRenderer != null)
            {
                Bounds b = worldMapRenderer.bounds;
                u = (worldPos.x - b.min.x) / b.size.x;
                v = (worldPos.y - b.min.y) / b.size.y;
            }
            else
            {
                u = (worldPos.x / WorldWidth) + 0.5f;
                v = (worldPos.y / WorldHeight) + 0.5f;
            }

            if (u < 0f || u >= 1f || v < 0f || v >= 1f) return -1;

            int px = Mathf.Clamp(Mathf.FloorToInt(u * MapWidth), 0, MapWidth - 1);
            int py = Mathf.Clamp(Mathf.FloorToInt(v * MapHeight), 0, MapHeight - 1);
            return _pixelToProvinceIndex[py * MapWidth + px];
        }

        public Vector3 PixelCenterToWorld(int[] centerPx)
        {
            if (centerPx == null || centerPx.Length < 2) return Vector3.zero;
            float wx = (centerPx[0] / (float)MapWidth - 0.5f) * WorldWidth;
            float wy = (0.5f - centerPx[1] / (float)MapHeight) * WorldHeight;
            return new Vector3(wx, wy, 0f);
        }

        public bool FindCountrySafeLabelPlacement(
            int[] centerPx,
            string ownerId,
            float desiredHalfWidthWorld,
            out Vector3 safeWorldPos,
            out float safeWidthWorld)
        {
            safeWorldPos = PixelCenterToWorld(centerPx);
            safeWidthWorld = Mathf.Max(0.24f, desiredHalfWidthWorld * 2f);

            var world = WorldStateManager.Instance;
            if (_pixelToProvinceIndex == null || world == null || centerPx == null || centerPx.Length < 2 || string.IsNullOrEmpty(ownerId))
                return false;

            int cx = Mathf.Clamp(centerPx[0], 0, MapWidth - 1);
            int cy = Mathf.Clamp((MapHeight - 1) - centerPx[1], 0, MapHeight - 1);
            int desiredHalfPx = Mathf.Clamp(Mathf.CeilToInt(desiredHalfWidthWorld * 100f) + 2, 6, 56);
            int searchCap = Mathf.Max(desiredHalfPx + 4, 44);
            int targetY = cy - 6;

            bool found = false;
            int bestFits = -1;
            int bestClampedHw = -1;
            float bestDistSq = float.MaxValue;
            int bestX = cx;
            int bestY = cy;
            int bestHw = 0;

            for (int dy = -24; dy <= 24; dy += 2)
            {
                int ny = cy + dy;
                if (ny < 4 || ny >= MapHeight - 5) continue;

                for (int dx = -28; dx <= 28; dx += 2)
                {
                    int nx = cx + dx;
                    if (nx < 2 || nx >= MapWidth - 2) continue;
                    if (!IsPixelOwnedBy(nx, ny, ownerId, world)) continue;

                    int hw = MeasureCountrySafeHalfWidth(nx, ny, ownerId, world, searchCap);
                    if (hw <= 0) continue;

                    int fits = hw >= desiredHalfPx ? 1 : 0;
                    int clampedHw = Mathf.Min(hw, desiredHalfPx);
                    float ddx = nx - cx;
                    float ddy = ny - targetY;
                    float distSq = ddx * ddx + ddy * ddy;

                    if (!found
                        || fits > bestFits
                        || (fits == bestFits && clampedHw > bestClampedHw)
                        || (fits == bestFits && clampedHw == bestClampedHw && distSq < bestDistSq))
                    {
                        found = true;
                        bestFits = fits;
                        bestClampedHw = clampedHw;
                        bestDistSq = distSq;
                        bestX = nx;
                        bestY = ny;
                        bestHw = hw;
                    }
                }
            }

            if (!found) return false;

            float wx = (bestX / (float)MapWidth - 0.5f) * WorldWidth;
            float wy = (bestY / (float)MapHeight - 0.5f) * WorldHeight;
            safeWorldPos = new Vector3(wx, wy, 0f);
            safeWidthWorld = Mathf.Max(0.16f, (bestHw * 2) / 100f);
            return true;
        }

        public Vector3 FindCountryballPositionAvoidingLabel(
            int[] centerPx,
            string provinceId,
            string ownerId,
            Vector3 labelWorldPos,
            float labelHalfWidthWorld)
        {
            Vector3 defaultCenter = PixelCenterToWorld(centerPx);
            var world = WorldStateManager.Instance;
            if (_pixelToProvinceIndex == null || world == null || centerPx == null || centerPx.Length < 2)
                return defaultCenter;

            int cx = Mathf.Clamp(centerPx[0], 0, MapWidth - 1);
            int cy = Mathf.Clamp((MapHeight - 1) - centerPx[1], 0, MapHeight - 1);
            int lx = Mathf.Clamp(Mathf.RoundToInt((labelWorldPos.x / WorldWidth + 0.5f) * MapWidth), 0, MapWidth - 1);
            int ly = Mathf.Clamp(Mathf.RoundToInt((labelWorldPos.y / WorldHeight + 0.5f) * MapHeight), 0, MapHeight - 1);
            int halfWpx = Mathf.Clamp(Mathf.CeilToInt(labelHalfWidthWorld * 100f), 6, 40);

            bool found = false;
            int bestMarginScore = -1;
            float bestDistSq = float.MaxValue;
            int bestX = cx;
            int bestY = cy;

            for (int dy = -22; dy <= 22; dy += 2)
            {
                int by = cy + dy;
                if (by < 2 || by >= MapHeight - 2) continue;

                for (int dx = -24; dx <= 24; dx += 2)
                {
                    int bx = cx + dx;
                    if (bx < 2 || bx >= MapWidth - 2) continue;

                    if (!IsPixelInProvince(bx, by, provinceId, world)) continue;

                    if (Mathf.Abs(bx - lx) < (halfWpx + 6) && by > (ly - 8) && by < (ly + 11))
                        continue;

                    int marginScore = 0;
                    if (IsPixelInProvince(bx - 3, by, provinceId, world)
                        && IsPixelInProvince(bx + 3, by, provinceId, world)
                        && IsPixelInProvince(bx, by - 3, provinceId, world)
                        && IsPixelInProvince(bx, by + 3, provinceId, world))
                    {
                        marginScore = 2;
                    }
                    else if (IsPixelInProvince(bx - 1, by, provinceId, world)
                        && IsPixelInProvince(bx + 1, by, provinceId, world)
                        && IsPixelInProvince(bx, by - 1, provinceId, world)
                        && IsPixelInProvince(bx, by + 1, provinceId, world))
                    {
                        marginScore = 1;
                    }

                    float ddx = bx - cx;
                    float ddy = by - cy;
                    float distSq = ddx * ddx + ddy * ddy;

                    if (!found || marginScore > bestMarginScore || (marginScore == bestMarginScore && distSq < bestDistSq))
                    {
                        found = true;
                        bestMarginScore = marginScore;
                        bestDistSq = distSq;
                        bestX = bx;
                        bestY = by;
                    }
                }
            }

            if (!found) return defaultCenter;

            float wx = (bestX / (float)MapWidth - 0.5f) * WorldWidth;
            float wy = (bestY / (float)MapHeight - 0.5f) * WorldHeight;
            return new Vector3(wx, wy, 0f);
        }

        private bool IsPixelInProvince(int px, int py, string provinceId, WorldStateManager world)
        {
            if (px < 0 || px >= MapWidth || py < 0 || py >= MapHeight) return false;
            int idx = _pixelToProvinceIndex[py * MapWidth + px];
            if (idx < 0 || idx >= world.ProvinceList.Count) return false;
            return world.ProvinceList[idx].Data.id == provinceId;
        }

        private bool IsPixelOwnedBy(int px, int py, string ownerId, WorldStateManager world)
        {
            int idx = _pixelToProvinceIndex[py * MapWidth + px];
            if (idx < 0 || idx >= world.ProvinceList.Count) return false;
            return world.ProvinceList[idx].OwnerCountryId == ownerId;
        }

        private bool IsPixelSafeForCountry(int px, int py, string ownerId, WorldStateManager world)
        {
            if (px < 0 || px >= MapWidth || py < 0 || py >= MapHeight) return false;
            int idx = _pixelToProvinceIndex[py * MapWidth + px];
            if (idx < 0) return true;
            if (idx >= world.ProvinceList.Count) return false;
            return world.ProvinceList[idx].OwnerCountryId == ownerId;
        }

        private int MeasureCountrySafeHalfWidth(int cx, int cy, string ownerId, WorldStateManager world, int cap)
        {

            if (!IsPixelSafeForCountry(cx, cy - 3, ownerId, world)
                || !IsPixelSafeForCountry(cx, cy, ownerId, world)
                || !IsPixelSafeForCountry(cx, cy + 2, ownerId, world)
                || !IsPixelSafeForCountry(cx, cy + 4, ownerId, world))
            {
                return 0;
            }

            int hw = 0;
            while (hw < cap)
            {
                int nxt = hw + 1;
                if (!IsPixelSafeForCountry(cx - nxt, cy - 3, ownerId, world)
                    || !IsPixelSafeForCountry(cx + nxt, cy - 3, ownerId, world)
                    || !IsPixelSafeForCountry(cx - nxt, cy, ownerId, world)
                    || !IsPixelSafeForCountry(cx + nxt, cy, ownerId, world)
                    || !IsPixelSafeForCountry(cx - nxt, cy + 2, ownerId, world)
                    || !IsPixelSafeForCountry(cx + nxt, cy + 2, ownerId, world)
                    || !IsPixelSafeForCountry(cx - nxt, cy + 4, ownerId, world)
                    || !IsPixelSafeForCountry(cx + nxt, cy + 4, ownerId, world))
                {
                    break;
                }
                hw = nxt;
            }
            return hw;
        }
    }
}
