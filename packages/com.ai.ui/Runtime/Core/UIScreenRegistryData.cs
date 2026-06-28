using System;
using System.Collections.Generic;

namespace AI.UI
{
    public sealed class UIScreenRegistryData
    {
        private readonly Dictionary<Type, UIScreenDescriptor> m_byScreenType = new Dictionary<Type, UIScreenDescriptor>();
        private readonly Dictionary<string, UIScreenDescriptor> m_byAssetKey = new Dictionary<string, UIScreenDescriptor>(StringComparer.Ordinal);

        public int Count => m_byScreenType.Count;

        public IEnumerable<UIScreenDescriptor> Descriptors => m_byScreenType.Values;

        public bool Register(UIScreenDescriptor descriptor)
        {
            if (!descriptor.IsValid)
            {
                return false;
            }

            m_byScreenType[descriptor.ScreenType] = descriptor;
            m_byAssetKey[descriptor.AssetKey] = descriptor;
            return true;
        }

        public bool TryGet(Type screenType, out UIScreenDescriptor descriptor)
        {
            if (screenType == null)
            {
                descriptor = default;
                return false;
            }

            return m_byScreenType.TryGetValue(screenType, out descriptor);
        }

        public bool TryGetByAssetKey(string assetKey, out UIScreenDescriptor descriptor)
        {
            if (string.IsNullOrWhiteSpace(assetKey))
            {
                descriptor = default;
                return false;
            }

            return m_byAssetKey.TryGetValue(assetKey, out descriptor);
        }

        public void Clear()
        {
            m_byScreenType.Clear();
            m_byAssetKey.Clear();
        }
    }
}
