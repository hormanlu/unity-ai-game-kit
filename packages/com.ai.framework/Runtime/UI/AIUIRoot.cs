using System.Collections.Generic;
using AI.UI;
using UnityEngine;
using UnityEngine.UI;

namespace AI.Framework.UI
{
    public sealed class AIUIRoot : MonoBehaviour
    {
        [SerializeField] private Camera m_uiCamera;
        [SerializeField] private AIUIRootLayerBinding[] m_layerBindings;
        [SerializeField] private RectTransform m_safeAreaRoot;

        private readonly Dictionary<UILayerId, Transform> m_layerRoots = new Dictionary<UILayerId, Transform>();

        public Camera UICamera => m_uiCamera;

        public RectTransform SafeAreaRoot => m_safeAreaRoot;

        public int LayerCount => m_layerRoots.Count;

        public void BindRuntimeCamera(Camera runtimeCamera, bool disablePreviousCamera = false)
        {
            if (runtimeCamera == null || runtimeCamera == m_uiCamera)
            {
                return;
            }

            Camera previousCamera = m_uiCamera;
            m_uiCamera = runtimeCamera;
            ApplyCameraToCanvas(GetComponent<Canvas>(), runtimeCamera);

            if (m_layerBindings != null)
            {
                for (int i = 0; i < m_layerBindings.Length; i++)
                {
                    Transform root = m_layerBindings[i].Root;
                    if (root == null)
                    {
                        continue;
                    }

                    ApplyCameraToCanvas(root.GetComponent<Canvas>(), runtimeCamera);
                }
            }

            if (disablePreviousCamera && previousCamera != null && previousCamera != runtimeCamera)
            {
                previousCamera.gameObject.SetActive(false);
            }
        }

        public void RebuildLayerCache()
        {
            m_layerRoots.Clear();
            if (m_layerBindings == null)
            {
                return;
            }

            for (int i = 0; i < m_layerBindings.Length; i++)
            {
                AIUIRootLayerBinding binding = m_layerBindings[i];
                if (binding.Root != null)
                {
                    m_layerRoots[binding.Layer] = binding.Root;
                }
            }
        }

        public bool TryGetLayerRoot(UILayerId layer, out Transform root)
        {
            if (m_layerRoots.Count == 0)
            {
                RebuildLayerCache();
            }

            return m_layerRoots.TryGetValue(layer, out root) && root != null;
        }

        public AIUIRootDebugSnapshot GetDebugSnapshot(bool isPrefabBacked, string rootAssetKey)
        {
            return new AIUIRootDebugSnapshot(
                this != null,
                isPrefabBacked,
                name,
                m_layerRoots.Count,
                rootAssetKey);
        }

        private static void ApplyCameraToCanvas(Canvas canvas, Camera camera)
        {
            if (canvas == null)
            {
                return;
            }

            if (canvas.renderMode == RenderMode.ScreenSpaceCamera)
            {
                canvas.worldCamera = camera;
            }
        }

        public void Configure(Camera uiCamera, RectTransform safeAreaRoot, params AIUIRootLayerBinding[] layerBindings)
        {
            m_uiCamera = uiCamera;
            m_safeAreaRoot = safeAreaRoot;
            m_layerBindings = layerBindings;
            RebuildLayerCache();
        }
    }
}
