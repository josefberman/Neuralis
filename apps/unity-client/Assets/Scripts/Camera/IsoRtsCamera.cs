using UnityEngine;
using UnityEngine.EventSystems;

namespace Neuralis
{
    /// <summary>
    /// Low-FOV perspective RTS camera: WASD / drag pan, scroll zoom, Q/E 90° yaw, R reset.
    /// Matches the existing Neuralis web client controls.
    /// </summary>
    public class IsoRtsCamera : MonoBehaviour
    {
        [SerializeField] Transform cam;
        [SerializeField] Vector3 target = new(38f, 0f, 38f);
        [SerializeField] float elevationDeg = 38f;
        [SerializeField] float azimuthDeg = 45f;
        [SerializeField] float distance = 84f;
        [SerializeField] float fov = 32f;
        [SerializeField] float minDistance = 10f;
        [SerializeField] float maxDistance = 130f;
        [SerializeField] float rotateSpeed = 4.5f;

        float _azimuth;
        float? _rotatingTo;
        Camera _camera;

        public Transform Cam => cam;
        public Camera CameraComponent => _camera;

        public void SetView(Vector3 lookAt, float azimuthRadians, float dist, float elevDeg = -1f)
        {
            target = lookAt;
            _azimuth = azimuthRadians;
            _rotatingTo = null;
            distance = Mathf.Clamp(dist, minDistance, maxDistance);
            if (elevDeg > 0f) elevationDeg = elevDeg;
            Apply();
        }

        public void EnsureCamera()
        {
            if (cam == null)
            {
                var go = new GameObject("IsoCamera");
                _camera = go.AddComponent<Camera>();
                cam = go.transform;
            }
            else if (_camera == null)
            {
                _camera = cam.GetComponent<Camera>();
                if (_camera == null) _camera = cam.gameObject.AddComponent<Camera>();
            }

            _camera.nearClipPlane = 0.4f;
            _camera.farClipPlane = 520f;
            _camera.fieldOfView = fov;
            _camera.clearFlags = CameraClearFlags.Skybox;
            _camera.allowHDR = true;
            _camera.allowMSAA = true;
        }

        void Awake()
        {
            EnsureCamera();
            _azimuth = azimuthDeg * Mathf.Deg2Rad;
            Apply();
        }

        void Update()
        {
            var dt = Time.deltaTime;
            var pan = Vector2.zero;
            if (Input.GetKey(KeyCode.W)) pan.y -= 1;
            if (Input.GetKey(KeyCode.S)) pan.y += 1;
            if (Input.GetKey(KeyCode.A)) pan.x -= 1;
            if (Input.GetKey(KeyCode.D)) pan.x += 1;
            if (pan.sqrMagnitude > 0f)
                PanScreen(pan.x * distance * 0.9f * dt * 18f, pan.y * distance * 0.9f * dt * 18f);

            if (Input.GetKeyDown(KeyCode.Q)) RotateStep(-1);
            if (Input.GetKeyDown(KeyCode.E)) RotateStep(1);
            if (Input.GetKeyDown(KeyCode.R)) ResetView();

            if (Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2) ||
                Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.LeftAlt))
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                    PanScreen(Input.GetAxis("Mouse X") * 24f, -Input.GetAxis("Mouse Y") * 24f);
            }

            var scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
                distance = Mathf.Clamp(distance * (scroll > 0f ? 0.92f : 1.08f), minDistance, maxDistance);

            if (_rotatingTo.HasValue)
            {
                _azimuth = Mathf.LerpAngle(_azimuth * Mathf.Rad2Deg, _rotatingTo.Value * Mathf.Rad2Deg, 1f - Mathf.Exp(-rotateSpeed * dt)) * Mathf.Deg2Rad;
                if (Mathf.Abs(Mathf.DeltaAngle(_azimuth * Mathf.Rad2Deg, _rotatingTo.Value * Mathf.Rad2Deg)) < 0.4f)
                {
                    _azimuth = _rotatingTo.Value;
                    _rotatingTo = null;
                }
            }

            Apply();
        }

        public void RotateStep(int dir)
        {
            var current = _rotatingTo ?? _azimuth;
            _rotatingTo = current + dir * (Mathf.PI * 0.5f);
        }

        public void ResetView()
        {
            _azimuth = azimuthDeg * Mathf.Deg2Rad;
            _rotatingTo = null;
            distance = 84f;
            target = new Vector3(38f, 0f, 38f);
        }

        public void LookAtWorld(float x, float z)
        {
            target = new Vector3(x, 0f, z);
        }

        void PanScreen(float dx, float dy)
        {
            var forward = cam.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            var right = Vector3.Cross(forward, Vector3.up).normalized;
            var scale = distance * 0.0018f;
            target += right * (-dx * scale) + forward * (dy * scale);
        }

        void Apply()
        {
            EnsureCamera();
            var elev = elevationDeg * Mathf.Deg2Rad;
            var x = target.x + Mathf.Cos(_azimuth) * Mathf.Cos(elev) * distance;
            var y = target.y + Mathf.Sin(elev) * distance;
            var z = target.z + Mathf.Sin(_azimuth) * Mathf.Cos(elev) * distance;
            cam.position = new Vector3(x, y, z);
            cam.LookAt(target);
            if (_camera != null) _camera.fieldOfView = fov;
        }
    }
}
