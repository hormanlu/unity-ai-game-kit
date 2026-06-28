using UnityEngine;

namespace AI.Framework.UI
{
    /// <summary>
    /// Fits a RectTransform to the runtime safe area while preserving visual edge padding.
    /// Critical UI should anchor to this transform instead of the physical screen edges.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class AISafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private Vector2 m_minPadding = new Vector2(24f, 24f);

        private RectTransform m_rectTransform;
        private Rect m_lastSafeArea;
        private Vector2Int m_lastScreenSize;
        private Vector2 m_lastMinPadding;
        private bool m_isApplying;
        private bool m_forceApplyNextUpdate;

        private void Awake()
        {
            m_rectTransform = GetComponent<RectTransform>();
            ApplyIfNeeded(force: true);
        }

        private void OnEnable()
        {
            m_rectTransform = GetComponent<RectTransform>();
            ApplyIfNeeded(force: true);
        }

        private void Update()
        {
            bool force = m_forceApplyNextUpdate;
            m_forceApplyNextUpdate = false;
            ApplyIfNeeded(force);
        }

        private void OnRectTransformDimensionsChange()
        {
            ApplyIfNeeded(force: true);
        }

        private void OnValidate()
        {
            m_minPadding.x = Mathf.Max(0f, m_minPadding.x);
            m_minPadding.y = Mathf.Max(0f, m_minPadding.y);
            m_rectTransform = GetComponent<RectTransform>();
            if (Application.isPlaying)
            {
                m_forceApplyNextUpdate = true;
            }
        }

        private void ApplyIfNeeded(bool force)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (m_rectTransform == null)
            {
                return;
            }

            if (m_isApplying)
            {
                return;
            }

            AISafeAreaRuntimeOverride.TryGetSafeArea(out Rect safeArea, out Vector2Int screenSize);
            if (!force
                && safeArea == m_lastSafeArea
                && screenSize == m_lastScreenSize
                && m_minPadding == m_lastMinPadding)
            {
                return;
            }

            m_isApplying = true;
            try
            {
                if (screenSize.x <= 0 || screenSize.y <= 0)
                {
                    StretchWithPadding(m_minPadding);
                    return;
                }

                Vector2 anchorMin = safeArea.position;
                Vector2 anchorMax = safeArea.position + safeArea.size;
                anchorMin.x = Mathf.Clamp01(anchorMin.x / screenSize.x);
                anchorMin.y = Mathf.Clamp01(anchorMin.y / screenSize.y);
                anchorMax.x = Mathf.Clamp01(anchorMax.x / screenSize.x);
                anchorMax.y = Mathf.Clamp01(anchorMax.y / screenSize.y);

                m_rectTransform.anchorMin = anchorMin;
                m_rectTransform.anchorMax = anchorMax;
                m_rectTransform.offsetMin = m_minPadding;
                m_rectTransform.offsetMax = -m_minPadding;
            }
            finally
            {
                m_isApplying = false;
            }

            m_lastSafeArea = safeArea;
            m_lastScreenSize = screenSize;
            m_lastMinPadding = m_minPadding;
        }

        private void StretchWithPadding(Vector2 padding)
        {
            m_rectTransform.anchorMin = Vector2.zero;
            m_rectTransform.anchorMax = Vector2.one;
            m_rectTransform.offsetMin = padding;
            m_rectTransform.offsetMax = -padding;
        }
    }
}
