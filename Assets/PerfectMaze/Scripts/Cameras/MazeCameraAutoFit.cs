using UnityEngine;
using UniRx;

namespace MazeCam {
    [RequireComponent(typeof(Camera))]
    public class MazeCameraAutoFit : MonoBehaviour {
        [Header("Common")] public MazePlane plane = MazePlane.XY;

        [Tooltip("Lề mép quanh mê cung (đơn vị world)")]
        public float margin = 1.0f;

        [Tooltip("Tốc độ Lerp vị trí")] public float positionLerpSpeed = 7f;

        [Tooltip("Tốc độ Lerp size (orthographic) / khoảng cách (perspective)")]
        public float sizeLerpSpeed = 7f;

        [Header("Orthographic")] [Tooltip("Giới hạn kích thước ortho tối thiểu/tối đa")]
        public float minOrthoSize = 2f;

        public float maxOrthoSize = 500f;

        [Header("Perspective")] [Tooltip("Hệ số dư cho khoảng cách khi là camera perspective")]
        public float perspectivePadding = 1.1f;

        private Camera _cam;
        private CompositeDisposable _disposables;

        // Mục tiêu nội bộ
        private Vector3 _targetPos;
        private float _targetOrthoSize;
        private float _targetDistance;
        private Vector3 _lookCenter;
        private bool _hasTarget;

        void Awake() {
            _cam = GetComponent<Camera>();
        }

        void OnEnable() {
            _disposables = new CompositeDisposable();

            // Nhận sự kiện build mê cung từ UniRx
            MessageBroker.Default
                .Receive<MazeBuiltEvent>()
                .Subscribe(OnMazeBuilt)
                .AddTo(_disposables);
        }

        void OnDisable() {
            _disposables?.Dispose();
        }

        // MazeCameraAutoFit.cs (thay nội dung hàm OnMazeBuilt)
        private void OnMazeBuilt(MazeBuiltEvent e) {
            plane = e.plane;
            var bounds = e.GetWorldBounds();

            // Kích thước thực tế của mê cung theo mặt phẳng
            float worldW = (plane == MazePlane.XY) ? bounds.size.x : bounds.size.x;
            float worldH = (plane == MazePlane.XY) ? bounds.size.y : bounds.size.z;

            // Cộng lề 2 bên
            float mazeWidth = worldW + margin * 2f;
            float mazeHeight = worldH + margin * 2f;

            // Aspect theo pixelRect (chuẩn hơn _cam.aspect nếu viewport không full)
            var pr = _cam.pixelRect;
            float aspect = (pr.height > 0f) ? (pr.width / pr.height) : _cam.aspect;

            // Tâm mê cung theo mặt phẳng
            Vector3 center = bounds.center;

            if (plane == MazePlane.XY) {
                // Với top-down 2D (nhìn -Z), giữ nguyên Z hiện tại (ortho) hoặc tính theo khoảng cách (persp)
                _lookCenter = new Vector3(center.x, center.y, transform.position.z);
                _targetPos = _lookCenter;

                if (_cam.orthographic) {
                    float needed = Mathf.Max(mazeHeight * 0.5f, (mazeWidth * 0.5f) / aspect);
                    _targetOrthoSize = Mathf.Clamp(needed, minOrthoSize, maxOrthoSize);
                }
                else {
                    // Perspective: xét cả vertical FOV và horizontal FOV
                    float vFovRad = _cam.fieldOfView * Mathf.Deg2Rad;
                    float hFovRad = 2f * Mathf.Atan(Mathf.Tan(vFovRad * 0.5f) * aspect);

                    float halfH = mazeHeight * 0.5f;
                    float halfW = mazeWidth * 0.5f;

                    float distV = halfH / Mathf.Tan(vFovRad * 0.5f);
                    float distH = halfW / Mathf.Tan(hFovRad * 0.5f);

                    _targetDistance = Mathf.Max(distV, distH) * perspectivePadding;

                    // Đặt camera dọc theo forward hiện tại, nhìn về tâm mê cung
                    var forward = _cam.transform.forward;
                    _targetPos = new Vector3(center.x, center.y, center.z) - forward * _targetDistance;
                    _lookCenter = center;
                }
            }
            else // XZ
            {
                // Top-down 3D (nhìn -Y): giữ Y hiện tại (ortho) hoặc tính khoảng cách (persp)
                _lookCenter = new Vector3(center.x, transform.position.y, center.z);
                _targetPos = _lookCenter;

                if (_cam.orthographic) {
                    float needed = Mathf.Max(mazeHeight * 0.5f, (mazeWidth * 0.5f) / aspect);
                    _targetOrthoSize = Mathf.Clamp(needed, minOrthoSize, maxOrthoSize);
                }
                else {
                    float vFovRad = _cam.fieldOfView * Mathf.Deg2Rad;
                    float hFovRad = 2f * Mathf.Atan(Mathf.Tan(vFovRad * 0.5f) * aspect);

                    float halfH = mazeHeight * 0.5f;
                    float halfW = mazeWidth * 0.5f;

                    float distV = halfH / Mathf.Tan(vFovRad * 0.5f);
                    float distH = halfW / Mathf.Tan(hFovRad * 0.5f);

                    _targetDistance = Mathf.Max(distV, distH) * perspectivePadding;

                    var forward = _cam.transform.forward;
                    _targetPos = new Vector3(center.x, center.y, center.z) - forward * _targetDistance;
                    _lookCenter = center;
                }
            }

            _hasTarget = true;
        }

        void Update() {
            if (!_hasTarget) return;

            // Hệ số Lerp delta-time–independent
            float tPos = 1f - Mathf.Exp(-positionLerpSpeed * Time.deltaTime);
            float tSize = 1f - Mathf.Exp(-sizeLerpSpeed * Time.deltaTime);

            // Lerp vị trí
            transform.position = Vector3.Lerp(transform.position, _targetPos, tPos);

            if (_cam.orthographic) {
                _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, _targetOrthoSize, tSize);
            }
            else {
                // Với perspective, nếu bạn muốn camera luôn “nhìn về” center trong lúc di chuyển:
                var dir = (_lookCenter - transform.position);
                if (dir.sqrMagnitude > 0.0001f) {
                    var lookRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, tPos);
                }
            }
        }
    }
}