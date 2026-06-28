using UnityEngine;

namespace AI.Framework.UI
{
    public abstract class PanelBase : MonoBehaviour
    {
        public virtual void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        public virtual void ValidateBindings()
        {
        }
    }
}
