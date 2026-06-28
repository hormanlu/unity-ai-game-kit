using System;
using System.Collections.Generic;

namespace AI.UI
{
    public sealed class UIStackModel
    {
        private readonly List<Type> m_screenStack = new List<Type>();
        private readonly List<Type> m_popupStack = new List<Type>();

        public IReadOnlyList<Type> ScreenStack => m_screenStack;

        public IReadOnlyList<Type> PopupStack => m_popupStack;

        public void Push(UIScreenDescriptor descriptor)
        {
            if (descriptor.ScreenType == null)
            {
                return;
            }

            if (descriptor.ScreenMode == UIScreenMode.Popup)
            {
                m_popupStack.Add(descriptor.ScreenType);
                return;
            }

            if (descriptor.ScreenMode == UIScreenMode.Stack || descriptor.ScreenMode == UIScreenMode.Single)
            {
                m_screenStack.Add(descriptor.ScreenType);
            }
        }

        public void Remove(Type screenType)
        {
            if (screenType == null)
            {
                return;
            }

            m_screenStack.Remove(screenType);
            m_popupStack.Remove(screenType);
        }

        public void Clear()
        {
            m_screenStack.Clear();
            m_popupStack.Clear();
        }
    }
}
