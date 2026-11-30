#nullable enable

using UnityEngine;
using UnityEngine.UI;

namespace CatCode.Modals.Demo
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UIParticleSystem : MaskableGraphic
    {
        [SerializeField] private ParticleSystemRenderer _particleSystemRenderer = null!;
        [SerializeField] private Camera? _bakeCamera;
        [SerializeField] private Texture? _texture;

        private Mesh? _mesh;

        public override Texture mainTexture => _texture != null ? _texture : base.mainTexture;

        private void LateUpdate() => SetVerticesDirty();

        protected override void UpdateGeometry()
        {
            _mesh ??= new Mesh { name = nameof(UIParticleSystem) };
            _mesh.Clear();

            if (_particleSystemRenderer != null)
            {
                var bakeCamera = ResolveBakeCamera();
                if (bakeCamera != null)
                    _particleSystemRenderer.BakeMesh(_mesh, bakeCamera, ParticleSystemBakeMeshOptions.Default);
            }

            canvasRenderer.SetMesh(_mesh);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_mesh == null)
                return;

            if (Application.isPlaying)
                Destroy(_mesh);
            else
                DestroyImmediate(_mesh);
            _mesh = null;
        }

        private Camera? ResolveBakeCamera()
        {
            if (_bakeCamera != null)
                return _bakeCamera;

            if (canvas != null && canvas.worldCamera != null)
                return canvas.worldCamera;

            return Camera.main;
        }

#if UNITY_EDITOR
        protected override void Reset()
        {
            base.Reset();
            _particleSystemRenderer = GetComponent<ParticleSystemRenderer>();
            raycastTarget = false;
        }
#endif
    }
}
