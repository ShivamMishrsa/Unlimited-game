using Slidventure.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Slidventure.Game
{
    /// <summary>
    /// Real reflections. A second small camera draws the world upside down below the slope at the rider, and water, ice and
    /// wet ground show that picture. It only works where something can shine, and only on phones that are fast enough.
    /// </summary>
    public sealed class MirrorView : MonoBehaviour
    {
        const float Size = 0.4f;              // of the screen
        const float Far = 110f;

        static readonly int Picture = Shader.PropertyToID("_SlideMirror"), Shine = Shader.PropertyToID("_SlideShine"), Wave = Shader.PropertyToID("_SlideWave");

        Camera _main, _cam;
        RenderTexture _target;
        Vector3 _point, _normal = Vector3.up;
        float _strong, _wet;
        /// <summary>Set by the quality level.</summary>
        public static bool Allowed = true;

        public void Init(Camera main)
        {
            _main = main;
            _cam = gameObject.AddComponent<Camera>();
            _cam.enabled = false;
            _cam.depth = main.depth - 10f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.allowMSAA = false;
            _cam.allowHDR = false;
            _cam.useOcclusionCulling = false;
            var more = _cam.GetUniversalAdditionalCameraData();
            more.renderShadows = false;
            more.renderPostProcessing = false;
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            if (_target != null) _target.Release();
        }

        /// <summary>How wet or polished the ground of a world is when the sun shines.</summary>
        static float WetOf(PlaceKind place) => place == PlaceKind.Town ? 0.8f : place == PlaceKind.City ? 0.8f : place == PlaceKind.Volcano ? 0.55f : 0f;

        static bool Shiny(PlaceKind place) => place == PlaceKind.Town || place == PlaceKind.Jungle || place == PlaceKind.IceCave || place == PlaceKind.City || place == PlaceKind.Volcano;

        /// <summary>Called once in every frame, after the camera has moved.</summary>
        public void Follow(RunSimulation sim, TrackPath path, float wet, float dt)
        {
            var place = sim.Span.Place;
            bool lake = place == PlaceKind.Snow && (sim.Course.IsIce(sim.S + 4f) || sim.Course.IsIce(sim.S + 25f) || sim.Course.IsIce(sim.S + 50f));
            // High over a valley there is nothing close enough to shine.
            bool on = Allowed && !(sim.Gliding && sim.S < sim.Span.End - 30f) && (Shiny(place) || lake || wet > 0.1f);
            _strong = Mathf.MoveTowards(_strong, on ? 1f : 0f, dt * 3f);
            _wet = Mathf.MoveTowards(_wet, WetOf(place), dt);
            _cam.enabled = _strong > 0f;
            // The slope a little ahead of the rider is the mirror; further away the picture fades out.
            var f = path.At(sim.S + 9f);
            _point = f.Pos + f.Up * 0.02f;
            _normal = f.Up;
            if (_strong > 0f) Aim();
            Shader.SetGlobalVector(Shine, new Vector4(_strong, _wet, 0f, 0f));
        }

        public void Restart() { _strong = _wet = 0f; }

        /// <summary>Makes the picture and draws it once before it is needed.</summary>
        public void Warm() { if (Allowed) _strong = Mathf.Max(_strong, 0.1f); }

        void Aim()
        {
            int w = Mathf.Max(64, Mathf.RoundToInt(_main.pixelWidth * Size)), h = Mathf.Max(64, Mathf.RoundToInt(_main.pixelHeight * Size));
            if (_target == null || _target.width != w || _target.height != h)
            {
                if (_target != null) { _cam.targetTexture = null; _target.Release(); Destroy(_target); }
                _target = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Mirror", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, antiAliasing = 1 };
                _cam.targetTexture = _target;
            }
            // Empty places have no alpha, and the shader paints the sky there.
            var haze = Shader.GetGlobalColor("_SlideHaze");
            haze = haze.gamma; haze.a = 0f;
            _cam.backgroundColor = haze;
            _cam.fieldOfView = _main.fieldOfView;
            _cam.nearClipPlane = _main.nearClipPlane;
            _cam.farClipPlane = Far;
            _cam.cullingMask = _main.cullingMask & ~(1 << 5);

            float d = -Vector3.Dot(_normal, _point);
            Vector3 n = _normal;
            var mirror = Matrix4x4.identity;
            mirror.m00 = 1f - 2f * n.x * n.x; mirror.m01 = -2f * n.x * n.y; mirror.m02 = -2f * n.x * n.z; mirror.m03 = -2f * d * n.x;
            mirror.m10 = -2f * n.y * n.x; mirror.m11 = 1f - 2f * n.y * n.y; mirror.m12 = -2f * n.y * n.z; mirror.m13 = -2f * d * n.y;
            mirror.m20 = -2f * n.z * n.x; mirror.m21 = -2f * n.z * n.y; mirror.m22 = 1f - 2f * n.z * n.z; mirror.m23 = -2f * d * n.z;
            var at = _main.transform.position;
            transform.position = mirror.MultiplyPoint3x4(at);
            transform.rotation = Quaternion.LookRotation(mirror.MultiplyVector(_main.transform.forward), mirror.MultiplyVector(_main.transform.up));
            _cam.worldToCameraMatrix = _main.worldToCameraMatrix * mirror;
            // Nothing below the ground may be seen in it.
            _cam.projectionMatrix = Matrix4x4.Perspective(_main.fieldOfView, _main.aspect, _main.nearClipPlane, Far);
            var view = _cam.worldToCameraMatrix;
            Vector3 p = view.MultiplyPoint3x4(_point + n * 0.03f), q = view.MultiplyVector(n).normalized;
            _cam.projectionMatrix = _cam.CalculateObliqueMatrix(new Vector4(q.x, q.y, q.z, -Vector3.Dot(p, q)));
        }

        /// <summary>For pictures without a window: draws the mirror for the present shape of the main camera.</summary>
        public void DrawNow()
        {
            if (_strong <= 0f) return;
            Aim();
            _cam.Render();
        }

        void Begin(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _cam && camera != _main) return;
            var cmd = CommandBufferPool.Get("Mirror");
            if (camera == _cam)
            {
                cmd.SetInvertCulling(true);
                cmd.SetGlobalVector(Shine, new Vector4(0f, _wet, 0f, 0f));
                // Waves must not stick out of the mirror.
                cmd.SetGlobalVector(Wave, new Vector4(0f, Time.time, 0f, 0f));
                cmd.SetGlobalTexture(Picture, Texture2D.blackTexture);
            }
            else
            {
                cmd.SetInvertCulling(false);
                cmd.SetGlobalVector(Wave, Waves.Now);
                cmd.SetGlobalVector(Shine, new Vector4(_target != null ? _strong : 0f, _wet, 0f, 0f));
                cmd.SetGlobalTexture(Picture, _target != null ? (Texture)_target : Texture2D.blackTexture);
            }
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        void End(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _cam) return;
            var cmd = CommandBufferPool.Get("Mirror end");
            cmd.SetInvertCulling(false);
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }
}
