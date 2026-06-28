using System;
using AI.UI;
using UnityEngine;

namespace AI.Framework.UI
{
    [Serializable]
    public struct AIUIRootLayerBinding
    {
        [SerializeField] private UILayerId m_layer;
        [SerializeField] private Transform m_root;

        public AIUIRootLayerBinding(UILayerId layer, Transform root)
        {
            m_layer = layer;
            m_root = root;
        }

        public UILayerId Layer => m_layer;

        public Transform Root => m_root;
    }
}
