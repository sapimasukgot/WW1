using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using WW1GrandStrategy.Core;
using WW1GrandStrategy.Simulation;

namespace WW1GrandStrategy.Map
{
    /// <summary>
    /// Memetakan klik mouse atau hover pada peta dunia ke ID Provinsi secara O(1)
    /// menggunakan ProvinceMap.png (Color-Coded Lookup).
    /// Juga membangun IndexTex untuk shader pewarnaan peta GPU.
    /// </summary>
    public class ProvinceLookup : MonoBehaviour
    {
        public static ProvinceLookup Instance { get; private set; }

        [Header("Map References")]
        [SerializeField] private Texture2D provinceLookupTexture;
        [SerializeField] private SpriteRenderer worldMapRenderer;

        public int MapWidth { get; private set; } = 4096;
        public int MapHeight { get; private set; } = 2048;
        public float WorldWidth => MapWidth / 100f;   // 40.96 unit pada PPU 100
        public float WorldHeight => MapHeight / 100f; // 20.48 unit pada PPU 100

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

            // Petakan warna RGB -> indeks di WorldStateManager.ProvinceList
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

            // PENTING: linear: true agar Unity tidak menerapkan gamma sRGB->Linear pada data indeks provinsi!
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

            // Tekan Escape untuk membatalkan pilihan region
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && SelectedProvinceIndex != -1)
            {
                DeselectProvince();
            }

            var mouse = Mouse.current;
            if (mouse == null) return;

            // Abaikan hover/klik peta jika kursor berada di atas elemen UI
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
                var prov = idx >= 0 ? WorldStateManager.Instance.ProvinceList[idx] : null;
                OnProvinceHovered?.Invoke(prov);
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                _leftPressStartedValid = true;
                _leftPressPos = screenPos;
            }

            // Pilih provinsi hanya saat klik-lepas dengan pergeseran <= 8px;
            // klik ulang provinsi yang sama atau klik laut akan melakukan unselect.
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
            if (idx < 0 || idx >= world.ProvinceList.Count) return;

            SelectedProvinceIndex = idx;
            SelectedProvince = world.ProvinceList[idx];
            OnProvinceSelected?.Invoke(SelectedProvince);
        }

        public void SelectProvinceById(string provinceId)
        {
            var world = WorldStateManager.Instance;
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

        /// <summary>
        /// Mengonversi center_px (koordinat Pillow top-down) ke posisi dunia Unity.
        /// </summary>
        public Vector3 PixelCenterToWorld(int[] centerPx)
        {
            if (centerPx == null || centerPx.Length < 2) return Vector3.zero;
            float wx = (centerPx[0] / (float)MapWidth - 0.5f) * WorldWidth;
            float wy = (0.5f - centerPx[1] / (float)MapHeight) * WorldHeight;
            return new Vector3(wx, wy, 0f);
        }
    }
}
