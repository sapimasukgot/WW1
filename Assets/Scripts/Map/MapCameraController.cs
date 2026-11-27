using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

namespace WW1GrandStrategy.Map
{
    /// <summary>
    /// Kamera strategi PC:
    /// - Panning: Hold Klik Kiri (drag), Middle/Right Mouse Drag, WASD / Arrow Keys, dan Edge-Scroll opsional.
    /// - Zoom: Mouse Scroll Wheel responsif dan terkunci di batas peta dunia.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class MapCameraController : MonoBehaviour
    {
        [Header("Pan & Zoom")]
        [SerializeField] private float keyPanSpeed = 16f;
        [SerializeField] private float panSmoothing = 14f;
        [SerializeField] private float dragThresholdPx = 8f;
        [SerializeField] private float zoomStepFraction = 0.14f;
        [SerializeField] private float zoomSmooth = 14f;
        [SerializeField] private float minOrthoSize = 1.0f;
        [SerializeField] private float maxOrthoSize = 8.8f;
        [SerializeField] private float mapEdgeMargin = 2.5f;

        [Header("Edge Scrolling")]
        [SerializeField] private bool enableEdgeScroll = false;
        [SerializeField] private float edgeThicknessPx = 14f;

        private Camera _cam;
        private float _targetZoom;
        private Vector3 _targetPos;

        private bool _pointerPressed;
        private bool _isDragging;
        private bool _isLeftDragCandidate;
        private Vector2 _pressScreenPos;
        private Vector2 _prevScreenPos;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            _targetZoom = Mathf.Clamp(_cam.orthographicSize, minOrthoSize, maxOrthoSize);
            _targetPos = transform.position;
        }

        private void Start()
        {
            FocusOnWorldPoint(new Vector3(1.5f, 3.6f, 0f), 4.0f);
        }

        public void FocusOnWorldPoint(Vector3 worldPos, float orthoSize = -1f)
        {
            if (orthoSize > 0f)
            {
                _targetZoom = Mathf.Clamp(orthoSize, minOrthoSize, maxOrthoSize);
                _cam.orthographicSize = _targetZoom;
            }
            _targetPos = ClampToMapBounds(new Vector3(worldPos.x, worldPos.y, transform.position.z));
            transform.position = _targetPos;
        }

        private void Update()
        {
            HandleKeyboardPan();
            HandleMouseDrag();
            HandleZoom();

            if (!_isDragging)
            {
                _targetPos = ClampToMapBounds(_targetPos);
                transform.position = Vector3.Lerp(transform.position, _targetPos, Time.unscaledDeltaTime * panSmoothing);
            }
        }

        private bool IsTypingInTextField()
        {
            if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null)
                return false;
            return EventSystem.current.currentSelectedGameObject.GetComponent<TMP_InputField>() != null;
        }

        private void HandleKeyboardPan()
        {
            if (IsTypingInTextField()) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            Vector2 dir = Vector2.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) dir.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) dir.y -= 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir.x += 1f;

            if (enableEdgeScroll && Mouse.current != null && Application.isFocused)
            {
                Vector2 mp = Mouse.current.position.ReadValue();
                if (mp.x <= edgeThicknessPx) dir.x -= 1f;
                else if (mp.x >= Screen.width - edgeThicknessPx) dir.x += 1f;
                if (mp.y <= edgeThicknessPx) dir.y -= 1f;
                else if (mp.y >= Screen.height - edgeThicknessPx) dir.y += 1f;
            }

            if (dir.sqrMagnitude > 0.001f)
            {
                float zoomScale = Mathf.Clamp(_cam.orthographicSize / 4.0f, 0.45f, 2.2f);
                Vector3 move = new Vector3(dir.x, dir.y, 0f).normalized * (keyPanSpeed * zoomScale * Time.unscaledDeltaTime);
                _targetPos = ClampToMapBounds(_targetPos + move);
            }
        }

        private void HandleMouseDrag()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool leftDown = mouse.leftButton.wasPressedThisFrame;
            bool altDown = mouse.middleButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;

            if ((leftDown || altDown) && !overUI)
            {
                _pointerPressed = true;
                _isLeftDragCandidate = leftDown && !altDown;
                _isDragging = altDown; // Middle/right langsung drag; left tunggu melewati threshold klik
                _pressScreenPos = mouse.position.ReadValue();
                _prevScreenPos = _pressScreenPos;
            }

            bool anyHeld = mouse.leftButton.isPressed || mouse.middleButton.isPressed || mouse.rightButton.isPressed;
            if (!anyHeld)
            {
                _pointerPressed = false;
                _isDragging = false;
                _isLeftDragCandidate = false;
                return;
            }

            if (!_pointerPressed) return;

            Vector2 mp = mouse.position.ReadValue();
            if (!_isDragging && _isLeftDragCandidate && Vector2.Distance(mp, _pressScreenPos) > dragThresholdPx)
            {
                _isDragging = true;
                _prevScreenPos = mp;
            }

            if (_isDragging)
            {
                Vector2 screenDelta = mp - _prevScreenPos;
                _prevScreenPos = mp;

                float worldUnitsPerPixel = (2f * _cam.orthographicSize) / Mathf.Max(1f, Screen.height);
                Vector3 worldDelta = new Vector3(-screenDelta.x * worldUnitsPerPixel, -screenDelta.y * worldUnitsPerPixel, 0f);
                Vector3 nextPos = ClampToMapBounds(transform.position + worldDelta);
                transform.position = nextPos;
                _targetPos = nextPos;
            }
        }

        private void HandleZoom()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    float notches = Mathf.Abs(scrollY) > 10f ? scrollY / 120f : Mathf.Sign(scrollY);
                    _targetZoom = Mathf.Clamp(_targetZoom * (1f - notches * zoomStepFraction), minOrthoSize, maxOrthoSize);
                }
            }

            _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, _targetZoom, Time.unscaledDeltaTime * zoomSmooth);
        }

        private Vector3 ClampToMapBounds(Vector3 pos)
        {
            float halfW = (ProvinceLookup.Instance != null ? ProvinceLookup.Instance.WorldWidth * 0.5f : 20.48f) + mapEdgeMargin;
            float halfH = (ProvinceLookup.Instance != null ? ProvinceLookup.Instance.WorldHeight * 0.5f : 10.24f) + mapEdgeMargin;

            float camHalfH = _cam.orthographicSize;
            float camHalfW = camHalfH * _cam.aspect;

            float maxX = Mathf.Max(0f, halfW - camHalfW);
            float maxY = Mathf.Max(0f, halfH - camHalfH);

            pos.x = Mathf.Clamp(pos.x, -maxX, maxX);
            pos.y = Mathf.Clamp(pos.y, -maxY, maxY);
            return pos;
        }
    }
}
