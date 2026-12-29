using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Yunting
{
    // A single, unlit floor decal. Its local XZ frame follows the item's yaw.
    // The controller uses the same Lift and Radius for pointer hit testing.
    public sealed class HomeGizmo : IDisposable
    {
        public const float Lift = .045f;
        static readonly int Shape = Shader.PropertyToID("_GuideShape");
        static readonly int State = Shader.PropertyToID("_GuideState");

        readonly GameObject root;
        readonly Mesh quad;
        readonly Material ink;
        bool disposed;

        public static float Radius(float width, float depth)
        {
            return Mathf.Max(.24f, .5f * Mathf.Sqrt(width * width + depth * depth) + Mathf.Clamp(.36f * Mathf.Max(width,depth), .11f, .20f));
        }

        public HomeGizmo(Transform parent)
        {
            if (!parent) throw new ArgumentNullException("parent");
            var shader = Resources.Load<Shader>("YT/YuntingGuide");
            if (!shader || !shader.isSupported) throw new InvalidOperationException("无法加载家具摆放引导材质");
            const HideFlags flags = HideFlags.HideAndDontSave;
            root = new GameObject("云庭 · 摆放引导") { hideFlags = flags, layer = 8 };
            root.SetActive(false);
            root.transform.SetParent(parent, false);

            quad = new Mesh { name = "YT · Guide plane", hideFlags = flags };
            quad.vertices = new[]
            {
                new Vector3(-1, 0, -1), new Vector3(-1, 0, 1),
                new Vector3(1, 0, 1), new Vector3(1, 0, -1)
            };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            quad.bounds = new Bounds(Vector3.zero, new Vector3(2, .02f, 2));
            quad.UploadMeshData(true);
            ink = new Material(shader) { name = "YT · Placement guide", hideFlags = flags };
            root.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ink;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderer.allowOcclusionWhenDynamic = false;
        }

        public void Show(Vector3 center, float width, float depth, float yaw, bool valid, bool rotating, bool hover, bool moving)
        {
            if (disposed) return;
            float radius = Radius(width, depth);
            float extent = radius + .21f;
            root.transform.SetPositionAndRotation(center + Vector3.up * Lift, Quaternion.Euler(0, yaw, 0));
            root.transform.localScale = new Vector3(extent, 1, extent);
            ink.SetVector(Shape, new Vector4(width * .5f, depth * .5f, radius, extent));
            ink.SetVector(State, new Vector4(valid ? 1 : 0, rotating ? 1 : 0, hover ? 1 : 0, moving ? 1 : 0));
            if (!root.activeSelf) root.SetActive(true);
        }

        public void Hide()
        {
            if (root && root.activeSelf) root.SetActive(false);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Hide();
            Release(root);
            Release(quad);
            Release(ink);
        }

        static void Release(Object value)
        {
            if (!value) return;
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }
    }
}
