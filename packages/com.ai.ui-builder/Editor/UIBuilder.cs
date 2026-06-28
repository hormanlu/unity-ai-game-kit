using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AI.UIBuilder.Editor
{
    public static class UGUIBuilder
    {
        private static readonly int UiLayer = LayerMask.NameToLayer("UI");

        public static GameObject CreateRoot(string name)
        {
            GameObject root = new GameObject(name, typeof(RectTransform));
            root.layer = UiLayer;
            Stretch(root.GetComponent<RectTransform>());
            return root;
        }

        public static GameObject InstantiatePrefab(string assetPath, Transform parent, string name)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                throw new System.InvalidOperationException("UI prefab not found: " + assetPath);
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (instance == null)
            {
                throw new System.InvalidOperationException("Failed to instantiate UI prefab: " + assetPath);
            }

            instance.name = name;
            instance.layer = UiLayer;
            SetLayerRecursively(instance.transform, UiLayer);
            return instance;
        }

        public static TextMeshProUGUI CreateText(
            Transform parent,
            string name,
            string text,
            float fontSize,
            FontStyles style,
            TextAlignmentOptions alignment,
            Vector2 position,
            Vector2 size,
            Color color,
            TextWrappingModes wrappingMode = TextWrappingModes.Normal)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.layer = UiLayer;
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            SetCentered(rect, position, size);

            TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.alignment = alignment;
            label.color = color;
            label.textWrappingMode = wrappingMode;
            label.raycastTarget = false;
            return label;
        }

        public static RectTransform CreateHorizontalGroup(
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size,
            float spacing,
            TextAnchor alignment = TextAnchor.MiddleCenter,
            bool fitContent = false)
        {
            GameObject go = CreateLayoutRoot<HorizontalLayoutGroup>(parent, name, position, size, spacing, alignment);
            if (fitContent)
            {
                AddContentSizeFitter(go, ContentSizeFitter.FitMode.PreferredSize, ContentSizeFitter.FitMode.PreferredSize);
            }

            return go.GetComponent<RectTransform>();
        }

        public static RectTransform CreateAnchoredHorizontalGroup(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            float spacing,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            GameObject go = CreateAnchoredLayoutRoot<HorizontalLayoutGroup>(parent, name, anchorMin, anchorMax, offsetMin, offsetMax, spacing, alignment);
            return go.GetComponent<RectTransform>();
        }

        public static RectTransform CreateVerticalGroup(
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size,
            float spacing,
            TextAnchor alignment = TextAnchor.MiddleCenter,
            bool fitContent = false)
        {
            GameObject go = CreateLayoutRoot<VerticalLayoutGroup>(parent, name, position, size, spacing, alignment);
            if (fitContent)
            {
                AddContentSizeFitter(go, ContentSizeFitter.FitMode.PreferredSize, ContentSizeFitter.FitMode.PreferredSize);
            }

            return go.GetComponent<RectTransform>();
        }

        public static RectTransform CreateAnchoredVerticalGroup(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            float spacing,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            GameObject go = CreateAnchoredLayoutRoot<VerticalLayoutGroup>(parent, name, anchorMin, anchorMax, offsetMin, offsetMax, spacing, alignment);
            return go.GetComponent<RectTransform>();
        }

        public static RectTransform CreateGridGroup(
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size,
            Vector2 cellSize,
            Vector2 spacing,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(GridLayoutGroup));
            go.layer = UiLayer;
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            SetCentered(rect, position, size);

            GridLayoutGroup grid = go.GetComponent<GridLayoutGroup>();
            grid.cellSize = cellSize;
            grid.spacing = spacing;
            grid.childAlignment = alignment;
            grid.constraint = GridLayoutGroup.Constraint.Flexible;
            return rect;
        }

        public static LayoutElement AddLayoutElement(
            GameObject go,
            float preferredWidth,
            float preferredHeight,
            float minWidth = -1f,
            float minHeight = -1f)
        {
            LayoutElement element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            element.preferredWidth = preferredWidth;
            element.preferredHeight = preferredHeight;
            if (minWidth >= 0f)
            {
                element.minWidth = minWidth;
            }

            if (minHeight >= 0f)
            {
                element.minHeight = minHeight;
            }

            return element;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        public static void SetCentered(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static void SetAnchored(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        public static void EnsureFolder(string parent, string child)
        {
            string fullPath = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(fullPath))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        public static void SetLayerRecursively(Transform transform, int layer)
        {
            if (transform == null)
            {
                return;
            }

            transform.gameObject.layer = layer;
            for (int i = 0; i < transform.childCount; i++)
            {
                SetLayerRecursively(transform.GetChild(i), layer);
            }
        }

        private static GameObject CreateLayoutRoot<T>(
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size,
            float spacing,
            TextAnchor alignment)
            where T : HorizontalOrVerticalLayoutGroup
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(T));
            go.layer = UiLayer;
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            SetCentered(rect, position, size);

            T layout = go.GetComponent<T>();
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.spacing = spacing;
            return go;
        }

        private static GameObject CreateAnchoredLayoutRoot<T>(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            float spacing,
            TextAnchor alignment)
            where T : HorizontalOrVerticalLayoutGroup
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(T));
            go.layer = UiLayer;
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            SetAnchored(rect, anchorMin, anchorMax, offsetMin, offsetMax);

            T layout = go.GetComponent<T>();
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.spacing = spacing;
            return go;
        }

        private static void AddContentSizeFitter(GameObject go, ContentSizeFitter.FitMode horizontal, ContentSizeFitter.FitMode vertical)
        {
            ContentSizeFitter fitter = go.GetComponent<ContentSizeFitter>() ?? go.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = horizontal;
            fitter.verticalFit = vertical;
        }
    }
}
