using UnityEngine;

namespace AI.Framework.UI
{
    public static class AISafeAreaRuntimeOverride
    {
        private const string EnabledKey = "AI.SafeAreaOverride.Enabled";
        private const string XKey = "AI.SafeAreaOverride.X";
        private const string YKey = "AI.SafeAreaOverride.Y";
        private const string WidthKey = "AI.SafeAreaOverride.Width";
        private const string HeightKey = "AI.SafeAreaOverride.Height";
        private const string ScreenWidthKey = "AI.SafeAreaOverride.ScreenWidth";
        private const string ScreenHeightKey = "AI.SafeAreaOverride.ScreenHeight";

        public static bool TryGetSafeArea(out Rect safeArea, out Vector2Int screenSize)
        {
#if UNITY_EDITOR
            if (PlayerPrefs.GetInt(EnabledKey, 0) == 1)
            {
                int screenWidth = Mathf.Max(1, PlayerPrefs.GetInt(ScreenWidthKey, Screen.width));
                int screenHeight = Mathf.Max(1, PlayerPrefs.GetInt(ScreenHeightKey, Screen.height));
                float x = PlayerPrefs.GetFloat(XKey, 0f);
                float y = PlayerPrefs.GetFloat(YKey, 0f);
                float width = PlayerPrefs.GetFloat(WidthKey, screenWidth);
                float height = PlayerPrefs.GetFloat(HeightKey, screenHeight);
                screenSize = new Vector2Int(screenWidth, screenHeight);
                safeArea = new Rect(x, y, width, height);
                return true;
            }
#endif
            screenSize = new Vector2Int(Screen.width, Screen.height);
            safeArea = Screen.safeArea;
            return false;
        }

#if UNITY_EDITOR
        public static void SetEditorOverride(Rect safeArea, Vector2Int screenSize)
        {
            PlayerPrefs.SetInt(EnabledKey, 1);
            PlayerPrefs.SetInt(ScreenWidthKey, Mathf.Max(1, screenSize.x));
            PlayerPrefs.SetInt(ScreenHeightKey, Mathf.Max(1, screenSize.y));
            PlayerPrefs.SetFloat(XKey, Mathf.Max(0f, safeArea.x));
            PlayerPrefs.SetFloat(YKey, Mathf.Max(0f, safeArea.y));
            PlayerPrefs.SetFloat(WidthKey, Mathf.Max(1f, safeArea.width));
            PlayerPrefs.SetFloat(HeightKey, Mathf.Max(1f, safeArea.height));
            PlayerPrefs.Save();
        }

        public static void ClearEditorOverride()
        {
            PlayerPrefs.DeleteKey(EnabledKey);
            PlayerPrefs.DeleteKey(XKey);
            PlayerPrefs.DeleteKey(YKey);
            PlayerPrefs.DeleteKey(WidthKey);
            PlayerPrefs.DeleteKey(HeightKey);
            PlayerPrefs.DeleteKey(ScreenWidthKey);
            PlayerPrefs.DeleteKey(ScreenHeightKey);
            PlayerPrefs.Save();
        }
#endif
    }
}
