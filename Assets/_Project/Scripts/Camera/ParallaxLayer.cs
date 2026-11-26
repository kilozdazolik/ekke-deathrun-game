using UnityEngine;

namespace Deathrun
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [Range(0f, 1f)]
        [SerializeField] private float screenSpeedRatio = 0.1f;
        [Tooltip("Keeps a centered panorama sprite covering the orthographic camera view.")]
        [SerializeField] private bool coverCameraView;

        private const float ViewPadding = 1.01f;

        private Camera _camera;
        private Vector3 _lastCameraPosition;
        private Vector3 _initialCameraPosition;
        private Vector3 _initialLayerPosition;
        private Vector3 _initialLocalScale;
        private Vector2 _panoramaHalfSize;

        private void Awake()
        {
            BindCamera();
        }

        private void LateUpdate()
        {
            if (cameraTransform == null)
            {
                BindCamera();
                if (cameraTransform == null) return;
            }

            Vector3 cameraPosition = cameraTransform.position;
            if (coverCameraView && _camera != null && _camera.orthographic &&
                _panoramaHalfSize.x > 0f && _panoramaHalfSize.y > 0f)
            {
                FitPanorama(cameraPosition);
            }
            else
            {
                float deltaX = cameraPosition.x - _lastCameraPosition.x;
                transform.position += Vector3.right * (deltaX * (1f - screenSpeedRatio));
            }

            _lastCameraPosition = cameraPosition;
        }

        private void BindCamera()
        {
            _camera = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : Camera.main;
            if (_camera != null) cameraTransform = _camera.transform;
            if (cameraTransform == null) return;

            _lastCameraPosition = _initialCameraPosition = cameraTransform.position;
            _initialLayerPosition = transform.position;
            _initialLocalScale = transform.localScale;
            if (coverCameraView && TryGetComponent(out SpriteRenderer renderer) && renderer.sprite != null)
                _panoramaHalfSize = renderer.bounds.extents;
        }

        private void FitPanorama(Vector3 cameraPosition)
        {
            float halfHeight = _camera.orthographicSize * ViewPadding;
            float halfWidth = halfHeight * _camera.aspect;
            float scale = Mathf.Max(1f, Mathf.Max(halfHeight / _panoramaHalfSize.y,
                halfWidth / _panoramaHalfSize.x));
            transform.localScale = _initialLocalScale * scale;

            float startOffset = _initialLayerPosition.x - _initialCameraPosition.x;
            float travel = (cameraPosition.x - _initialCameraPosition.x) * screenSpeedRatio;
            float availablePan = Mathf.Max(0f, _panoramaHalfSize.x * scale - halfWidth);
            float offset = Mathf.Clamp(startOffset - travel, -availablePan, availablePan);
            transform.position = new Vector3(cameraPosition.x + offset, cameraPosition.y,
                _initialLayerPosition.z);
        }
    }
}
