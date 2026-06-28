using System.Collections.Generic;

namespace AI.Framework.UI
{
    public sealed class UIScreenArgs
    {
        public static readonly UIScreenArgs Empty = new UIScreenArgs();

        private readonly Dictionary<string, object> m_values = new Dictionary<string, object>();

        public UIScreenArgs Set<T>(string key, T value)
        {
            m_values[key] = value;
            return this;
        }

        public bool TryGet<T>(string key, out T value)
        {
            if (m_values.TryGetValue(key, out object raw) && raw is T typed)
            {
                value = typed;
                return true;
            }

            value = default;
            return false;
        }
    }
}
