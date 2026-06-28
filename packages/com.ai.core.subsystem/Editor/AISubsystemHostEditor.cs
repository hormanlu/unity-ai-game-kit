using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace AI.Core.Subsystem
{
    [CustomEditor(typeof(AISubsystemHost))]
    public sealed class AISubsystemHostEditor : UnityEditor.Editor
    {
        private readonly Dictionary<string, bool> m_domainFoldouts = new Dictionary<string, bool>();
        private readonly Dictionary<string, bool> m_systemFoldouts = new Dictionary<string, bool>();
        private readonly Dictionary<string, bool> m_componentFoldouts = new Dictionary<string, bool>();
        private readonly Dictionary<string, bool> m_editableMemberFoldouts = new Dictionary<string, bool>();
        private GUIStyle m_titleStyle;
        private GUIStyle m_sectionStyle;

        public override void OnInspectorGUI()
        {
            AISubsystemHost host = (AISubsystemHost)target;
            EnsureStyles();
            bool runtimeEditingEnabled = GetRuntimeEditingEnabled(host);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"{host.HostDisplayName} System Host", m_titleStyle);
            EditorGUILayout.HelpBox(
                "A single runtime host owns all lifecycle domains. GameInstance, World, and Feature systems are grouped inside this host and managed by dedicated managers rather than separate GameObjects.",
                MessageType.Info);

            DrawSummary(host, ref runtimeEditingEnabled);
            EditorGUILayout.Space();
            DrawDomains(host, runtimeEditingEnabled);

            if (Application.isPlaying)
            {
                Repaint();
            }
        }

        private void DrawSummary(AISubsystemHost host, ref bool runtimeEditingEnabled)
        {
            using (new EditorGUILayout.VerticalScope("box"))
            {
                EditorGUILayout.LabelField("Summary", m_sectionStyle);
                DrawReadOnlyField("Host", host.HostDisplayName);
                DrawReadOnlyField("Domain Count", host.DomainCount.ToString());
                DrawReadOnlyField("System Count", host.SystemCount.ToString());
                DrawReadOnlyField("Component Count", host.ComponentCount.ToString());
                DrawReadOnlyField("Playing", Application.isPlaying ? "Yes" : "No");

                if (!Application.isPlaying)
                {
                    return;
                }

                EditorGUILayout.Space(4f);
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PrefixLabel("Runtime Editing");
                    string buttonText = runtimeEditingEnabled ? "Disable Editing" : "Enable Editing";
                    if (GUILayout.Button(buttonText, GUILayout.Width(140f)))
                    {
                        runtimeEditingEnabled = !runtimeEditingEnabled;
                        SetRuntimeEditingEnabled(host, runtimeEditingEnabled);
                        GUIUtility.ExitGUI();
                    }
                }

                if (runtimeEditingEnabled)
                {
                    EditorGUILayout.HelpBox(
                        "Runtime editing is enabled. You can add or remove systems/components and modify members that are explicitly marked as runtime-editable.",
                        MessageType.Warning);
                }
            }
        }

        private void DrawDomains(AISubsystemHost host, bool runtimeEditingEnabled)
        {
            using (new EditorGUILayout.VerticalScope("box"))
            {
                EditorGUILayout.LabelField("Domains", m_sectionStyle);

                if (!Application.isPlaying)
                {
                    EditorGUILayout.HelpBox("Enter Play Mode to inspect live subsystem and component state.", MessageType.None);
                    return;
                }

                IReadOnlyList<Type> domainTypes = host.DomainTypes;
                for (int index = 0; index < domainTypes.Count; index++)
                {
                    Type domainType = domainTypes[index];
                    string domainKey = domainType.FullName;
                    bool expanded = m_domainFoldouts.TryGetValue(domainKey, out bool state) && state;

                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        string header = $"{AISubsystemTypeUtility.GetHostDisplayName(domainType)} Domain    Systems: {host.GetSystemCount(domainType)}    Components: {host.GetComponentCount(domainType)}";
                        expanded = EditorGUILayout.BeginFoldoutHeaderGroup(expanded, header);
                        m_domainFoldouts[domainKey] = expanded;

                        if (expanded)
                        {
                            DrawDomainDetail(host, domainType, runtimeEditingEnabled);
                        }

                        EditorGUILayout.EndFoldoutHeaderGroup();
                    }
                }
            }
        }

        private void DrawDomainDetail(AISubsystemHost host, Type domainType, bool runtimeEditingEnabled)
        {
            IReadOnlyList<AISubsystemBase> systems = host.GetSystems(domainType);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                DrawReadOnlyField("Domain", AISubsystemTypeUtility.GetHostDisplayName(domainType));
                DrawReadOnlyField("Domain Type", domainType.Name);
                DrawReadOnlyField("System Count", systems.Count.ToString());
                DrawReadOnlyField("Component Count", host.GetComponentCount(domainType).ToString());
            }

            if (runtimeEditingEnabled)
            {
                DrawAddSystemToolbar(host, domainType);
            }

            if (systems.Count == 0)
            {
                EditorGUILayout.HelpBox("No subsystems are currently registered in this domain.", MessageType.None);
                return;
            }

            foreach (IGrouping<AISubsystemPhase, AISubsystemBase> phaseGroup in systems.GroupBy(system => system.Phase))
            {
                using (new EditorGUILayout.VerticalScope("box"))
                {
                    EditorGUILayout.LabelField($"{phaseGroup.Key} Phase", m_sectionStyle);
                    foreach (AISubsystemBase subsystem in phaseGroup)
                    {
                        DrawSubsystemCard(host, domainType, subsystem, runtimeEditingEnabled);
                    }
                }
            }
        }

        private void DrawSubsystemCard(AISubsystemHost host, Type domainType, AISubsystemBase subsystem, bool runtimeEditingEnabled)
        {
            if (subsystem == null)
            {
                return;
            }

            string systemKey = $"{domainType.FullName}:{subsystem.GetType().FullName}";
            bool expanded = m_systemFoldouts.TryGetValue(systemKey, out bool state) && state;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                expanded = EditorGUILayout.Foldout(expanded, BuildSystemHeader(subsystem), true);
                m_systemFoldouts[systemKey] = expanded;

                if (expanded)
                {
                    EditorGUILayout.Space(2f);
                    DrawSystemDetail(host, subsystem, runtimeEditingEnabled);
                    DrawComponents(host, subsystem, systemKey, runtimeEditingEnabled);
                }
            }
        }

        private void DrawSystemDetail(AISubsystemHost host, AISubsystemBase subsystem, bool runtimeEditingEnabled)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("System Detail", m_sectionStyle);
                    GUILayout.FlexibleSpace();

                    if (runtimeEditingEnabled
                        && GUILayout.Button("Remove System", GUILayout.Width(120f))
                        && EditorUtility.DisplayDialog(
                            "Remove Runtime System",
                            $"Remove {subsystem.SubsystemName} from the current runtime host?",
                            "Remove",
                            "Cancel"))
                    {
                        TryPerformMutation(() => host.RemoveSystem(subsystem.GetType()));
                    }
                }

                DrawReadOnlyField("Name", subsystem.SubsystemName);
                DrawReadOnlyField("Type", subsystem.GetType().Name);
                DrawReadOnlyField("Lifecycle", AISubsystemTypeUtility.GetHostDisplayName(AISubsystemTypeUtility.ResolveHostType(subsystem.GetType())));
                DrawReadOnlyField("Initialized", subsystem.IsInitialized ? "Yes" : "No");
                DrawReadOnlyField("Auto Initialize", subsystem.AutoInitialize ? "Yes" : "No");
                DrawReadOnlyField("Priority", subsystem.Priority.ToString());
                DrawReadOnlyField("Phase", subsystem.Phase.ToString());
                DrawReadOnlyField("Tick Mode", subsystem.TickMode.ToString());
                DrawReadOnlyField("Component Count", subsystem.Components.Count.ToString());
                DrawRuntimeEditableMembers(subsystem, runtimeEditingEnabled, $"system:{subsystem.GetType().FullName}");
            }
        }

        private void DrawComponents(AISubsystemHost host, AISubsystemBase subsystem, string systemKey, bool runtimeEditingEnabled)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField($"Components ({subsystem.Components.Count})", m_sectionStyle);

                if (runtimeEditingEnabled)
                {
                    DrawAddComponentToolbar(host, subsystem, systemKey);
                    EditorGUILayout.Space(4f);
                }

                if (subsystem.Components.Count == 0)
                {
                    EditorGUILayout.HelpBox("No components are currently bound to this subsystem.", MessageType.None);
                    return;
                }

                for (int index = 0; index < subsystem.Components.Count; index++)
                {
                    AIComponentBase component = subsystem.Components[index];
                    if (component == null)
                    {
                        continue;
                    }

                    string componentKey = $"{systemKey}:{component.GetType().FullName}:{index}";
                    bool expanded = m_componentFoldouts.TryGetValue(componentKey, out bool state) && state;

                    using (new EditorGUILayout.VerticalScope("box"))
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            expanded = EditorGUILayout.Foldout(expanded, BuildComponentHeader(component), true);
                            m_componentFoldouts[componentKey] = expanded;

                            if (runtimeEditingEnabled
                                && GUILayout.Button("Remove", GUILayout.Width(72f))
                                && EditorUtility.DisplayDialog(
                                    "Remove Runtime Component",
                                    $"Remove {component.GetType().Name} from {subsystem.SubsystemName}?",
                                    "Remove",
                                    "Cancel"))
                            {
                                TryPerformMutation(() => host.RemoveComponent(subsystem.GetType(), component));
                            }
                        }

                        if (expanded)
                        {
                            EditorGUI.indentLevel++;
                            DrawComponentDetail(component, runtimeEditingEnabled, componentKey);
                            EditorGUI.indentLevel--;
                        }
                    }
                }
            }
        }

        private void DrawComponentDetail(AIComponentBase component, bool runtimeEditingEnabled, string componentKey)
        {
            EditorGUILayout.Space(2f);
            DrawReadOnlyField("Type", component.GetType().Name);
            DrawReadOnlyField("Initialized", component.IsInitialized ? "Yes" : "No");
            DrawReadOnlyField("Binding", component.IsPrimaryBinding ? "Primary" : "Secondary");

            List<(string Name, string Value)> properties = GetInspectableProperties(component);
            if (properties.Count > 0)
            {
                EditorGUILayout.Space(2f);
                EditorGUILayout.LabelField("Runtime Properties", m_sectionStyle);
                for (int index = 0; index < properties.Count; index++)
                {
                    DrawReadOnlyField(properties[index].Name, properties[index].Value);
                }
            }

            DrawRuntimeEditableMembers(component, runtimeEditingEnabled, componentKey);
        }

        private void DrawAddSystemToolbar(AISubsystemHost host, Type domainType)
        {
            List<Type> systemTypes = GetAddableSystemTypes(host, domainType);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Add Runtime System", m_sectionStyle);
                if (systemTypes.Count == 0)
                {
                    EditorGUILayout.HelpBox("No additional subsystem types are available for this domain.", MessageType.None);
                    return;
                }

                string popupKey = $"system-add:{domainType.FullName}";
                int selectedIndex = Mathf.Clamp(SessionState.GetInt(popupKey, 0), 0, Mathf.Max(systemTypes.Count - 1, 0));
                string[] options = systemTypes.Select(type => type.Name).ToArray();

                using (new EditorGUILayout.HorizontalScope())
                {
                    selectedIndex = EditorGUILayout.Popup(selectedIndex, options);
                    SessionState.SetInt(popupKey, selectedIndex);

                    if (GUILayout.Button("Add System", GUILayout.Width(100f)))
                    {
                        TryPerformMutation(() => host.AddSystem(systemTypes[selectedIndex]));
                    }
                }
            }
        }

        private void DrawAddComponentToolbar(AISubsystemHost host, AISubsystemBase subsystem, string systemKey)
        {
            List<Type> componentTypes = GetAddableComponentTypes(subsystem);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Add Runtime Component", m_sectionStyle);
                if (componentTypes.Count == 0)
                {
                    EditorGUILayout.HelpBox("No compatible component types were discovered for this subsystem.", MessageType.None);
                    return;
                }

                string popupKey = $"component-add:{systemKey}";
                int selectedIndex = Mathf.Clamp(SessionState.GetInt(popupKey, 0), 0, Mathf.Max(componentTypes.Count - 1, 0));
                string[] options = componentTypes.Select(type => type.Name).ToArray();

                using (new EditorGUILayout.HorizontalScope())
                {
                    selectedIndex = EditorGUILayout.Popup(selectedIndex, options);
                    SessionState.SetInt(popupKey, selectedIndex);

                    if (GUILayout.Button("Add Component", GUILayout.Width(120f)))
                    {
                        Type componentType = componentTypes[selectedIndex];
                        bool isPrimaryBinding = IsPrimaryBinding(componentType, subsystem.GetType());
                        TryPerformMutation(() => host.AddComponent(subsystem.GetType(), componentType, isPrimaryBinding));
                    }
                }
            }
        }

        private void DrawRuntimeEditableMembers(object owner, bool runtimeEditingEnabled, string keyPrefix)
        {
            List<MemberInfo> editableMembers = GetRuntimeEditableMembers(owner.GetType());
            if (editableMembers.Count == 0)
            {
                return;
            }

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("Editable Runtime Members", m_sectionStyle);

            for (int index = 0; index < editableMembers.Count; index++)
            {
                MemberInfo member = editableMembers[index];
                Type memberType = GetMemberType(member);
                object value = GetMemberValue(owner, member);
                string memberKey = $"{keyPrefix}:{member.Name}";

                if (IsSimpleType(memberType) || typeof(UnityEngine.Object).IsAssignableFrom(memberType))
                {
                    DrawEditableValue(owner, member, value, memberType, runtimeEditingEnabled);
                    continue;
                }

                bool expanded = m_editableMemberFoldouts.TryGetValue(memberKey, out bool isExpanded) && isExpanded;
                expanded = EditorGUILayout.Foldout(expanded, member.Name, true);
                m_editableMemberFoldouts[memberKey] = expanded;
                if (!expanded)
                {
                    continue;
                }

                if (value == null)
                {
                    EditorGUILayout.HelpBox("Current value is null and cannot be edited.", MessageType.None);
                    continue;
                }

                EditorGUI.indentLevel++;
                DrawNestedEditableMembers(value, runtimeEditingEnabled);
                EditorGUI.indentLevel--;
            }
        }

        private void DrawNestedEditableMembers(object owner, bool runtimeEditingEnabled)
        {
            FieldInfo[] fields = owner.GetType()
                .GetFields(BindingFlags.Instance | BindingFlags.Public)
                .Where(field => IsSimpleType(field.FieldType) || typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType))
                .ToArray();

            for (int index = 0; index < fields.Length; index++)
            {
                FieldInfo field = fields[index];
                DrawEditableValue(owner, field, field.GetValue(owner), field.FieldType, runtimeEditingEnabled);
            }

            PropertyInfo[] properties = owner.GetType()
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(info =>
                    info.CanRead
                    && info.GetIndexParameters().Length == 0
                    && (IsSimpleType(info.PropertyType) || typeof(UnityEngine.Object).IsAssignableFrom(info.PropertyType)))
                .ToArray();

            for (int index = 0; index < properties.Length; index++)
            {
                PropertyInfo property = properties[index];
                DrawEditableValue(owner, property, property.GetValue(owner), property.PropertyType, runtimeEditingEnabled);
            }
        }

        private void DrawEditableValue(object owner, MemberInfo member, object value, Type valueType, bool runtimeEditingEnabled)
        {
            bool canWrite = runtimeEditingEnabled && CanWriteMember(member);
            EditorGUI.BeginDisabledGroup(!canWrite);
            EditorGUI.BeginChangeCheck();
            object editedValue = DrawValueField(member.Name, value, valueType);
            bool changed = EditorGUI.EndChangeCheck();
            EditorGUI.EndDisabledGroup();

            if (!changed || !canWrite)
            {
                return;
            }

            SetMemberValue(owner, member, editedValue);
            EditorUtility.SetDirty((UnityEngine.Object)target);
        }

        private static object DrawValueField(string label, object value, Type valueType)
        {
            if (valueType == typeof(string))
            {
                return EditorGUILayout.TextField(label, value as string ?? string.Empty);
            }

            if (valueType == typeof(int))
            {
                return EditorGUILayout.IntField(label, value is int intValue ? intValue : default);
            }

            if (valueType == typeof(float))
            {
                return EditorGUILayout.FloatField(label, value is float floatValue ? floatValue : default);
            }

            if (valueType == typeof(double))
            {
                return EditorGUILayout.DoubleField(label, value is double doubleValue ? doubleValue : default);
            }

            if (valueType == typeof(long))
            {
                return EditorGUILayout.LongField(label, value is long longValue ? longValue : default);
            }

            if (valueType == typeof(bool))
            {
                return EditorGUILayout.Toggle(label, value is bool boolValue && boolValue);
            }

            if (valueType.IsEnum)
            {
                Enum enumValue = value as Enum ?? (Enum)Enum.GetValues(valueType).GetValue(0);
                return EditorGUILayout.EnumPopup(label, enumValue);
            }

            if (typeof(UnityEngine.Object).IsAssignableFrom(valueType))
            {
                return EditorGUILayout.ObjectField(label, value as UnityEngine.Object, valueType, true);
            }

            DrawReadOnlyField(label, FormatValue(value));
            return value;
        }

        private static List<Type> GetAddableSystemTypes(AISubsystemHost host, Type domainType)
        {
            HashSet<Type> registeredTypes = host.GetSystems(domainType).Select(system => system.GetType()).ToHashSet();
            IAISubsystemRegistry registry = new AIReflectionSubsystemRegistry();
            return registry.EnumerateSystemTypes()
                .Where(type =>
                    type != null
                    && !type.IsAbstract
                    && typeof(AISubsystemBase).IsAssignableFrom(type)
                    && !registeredTypes.Contains(type)
                    && AISubsystemTypeUtility.ResolveHostType(type) == domainType
                    && Attribute.GetCustomAttribute(type, typeof(AISubsystemAttribute)) != null)
                .OrderBy(type => type.Name)
                .ToList();
        }

        private static List<Type> GetAddableComponentTypes(AISubsystemBase subsystem)
        {
            IAISubsystemRegistry registry = new AIReflectionSubsystemRegistry();
            Type subsystemType = subsystem.GetType();
            return registry.EnumerateComponentTypes()
                .Where(type =>
                    type != null
                    && !type.IsAbstract
                    && typeof(AIComponentBase).IsAssignableFrom(type)
                    && IsCompatibleComponentType(type, subsystemType))
                .OrderBy(type => type.Name)
                .ToList();
        }

        private static bool IsCompatibleComponentType(Type componentType, Type subsystemType)
        {
            AIComponentBindAttribute binding = (AIComponentBindAttribute)Attribute.GetCustomAttribute(componentType, typeof(AIComponentBindAttribute));
            if (binding == null)
            {
                return false;
            }

            if (binding.PrimarySubsystemType == subsystemType)
            {
                return true;
            }

            Type[] additionalSubsystemTypes = binding.AdditionalSubsystemTypes ?? Array.Empty<Type>();
            return additionalSubsystemTypes.Contains(subsystemType);
        }

        private static bool IsPrimaryBinding(Type componentType, Type subsystemType)
        {
            AIComponentBindAttribute binding = (AIComponentBindAttribute)Attribute.GetCustomAttribute(componentType, typeof(AIComponentBindAttribute));
            return binding == null || binding.PrimarySubsystemType == subsystemType;
        }

        private static List<(string Name, string Value)> GetInspectableProperties(AIComponentBase component)
        {
            List<(string Name, string Value)> properties = new List<(string Name, string Value)>();
            PropertyInfo[] infos = component.GetType()
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(info => info.CanRead && info.GetIndexParameters().Length == 0)
                .ToArray();

            for (int index = 0; index < infos.Length; index++)
            {
                PropertyInfo info = infos[index];
                if (info.Name == nameof(AIComponentBase.Subsystem) || info.Name == nameof(AIComponentBase.Context))
                {
                    continue;
                }

                object value;
                try
                {
                    value = info.GetValue(component);
                }
                catch (Exception exception)
                {
                    properties.Add((info.Name, $"<error: {exception.GetType().Name}>"));
                    continue;
                }

                properties.Add((info.Name, FormatValue(value)));
            }

            return properties;
        }

        private static string FormatValue(object value)
        {
            if (value == null)
            {
                return "null";
            }

            if (value is string text)
            {
                return text;
            }

            if (value is bool boolValue)
            {
                return boolValue ? "true" : "false";
            }

            if (value is Enum)
            {
                return value.ToString();
            }

            if (value is UnityEngine.Object unityObject)
            {
                return unityObject == null ? "null" : $"{unityObject.name} ({unityObject.GetType().Name})";
            }

            Type valueType = value.GetType();
            if (valueType.IsPrimitive || value is decimal)
            {
                return value.ToString();
            }

            return valueType.Name;
        }

        private static List<MemberInfo> GetRuntimeEditableMembers(Type targetType)
        {
            List<MemberInfo> members = targetType
                .GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(info => info.GetIndexParameters().Length == 0 && info.GetCustomAttribute<AIRuntimeEditableAttribute>() != null)
                .Cast<MemberInfo>()
                .ToList();

            members.AddRange(targetType
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(info => info.GetCustomAttribute<AIRuntimeEditableAttribute>() != null));

            return members.OrderBy(member => member.Name).ToList();
        }

        private static Type GetMemberType(MemberInfo member)
        {
            return member switch
            {
                PropertyInfo property => property.PropertyType,
                FieldInfo field => field.FieldType,
                _ => typeof(object)
            };
        }

        private static object GetMemberValue(object owner, MemberInfo member)
        {
            return member switch
            {
                PropertyInfo property => property.GetValue(owner),
                FieldInfo field => field.GetValue(owner),
                _ => null
            };
        }

        private static bool CanWriteMember(MemberInfo member)
        {
            return member switch
            {
                PropertyInfo property => property.GetSetMethod(true) != null,
                FieldInfo field => !field.IsInitOnly,
                _ => false
            };
        }

        private static void SetMemberValue(object owner, MemberInfo member, object value)
        {
            switch (member)
            {
                case PropertyInfo property:
                    property.GetSetMethod(true)?.Invoke(owner, new[] { value });
                    break;
                case FieldInfo field:
                    field.SetValue(owner, value);
                    break;
            }
        }

        private static bool GetRuntimeEditingEnabled(AISubsystemHost host)
        {
            return SessionState.GetBool(GetRuntimeEditingKey(host), false);
        }

        private static void SetRuntimeEditingEnabled(AISubsystemHost host, bool enabled)
        {
            SessionState.SetBool(GetRuntimeEditingKey(host), enabled);
        }

        private static string GetRuntimeEditingKey(AISubsystemHost host)
        {
#if UNITY_6000_0_OR_NEWER
            return $"ai.subsystem.host.runtime-editing.{host.GetEntityId()}";
#else
            return $"ai.subsystem.host.runtime-editing.{host.GetInstanceID()}";
#endif
        }

        private void TryPerformMutation(Action operation)
        {
            try
            {
                operation.Invoke();
                GUIUtility.ExitGUI();
            }
            catch (Exception exception)
            {
                EditorUtility.DisplayDialog("Runtime Edit Failed", exception.Message, "OK");
            }
        }

        private static string BuildSystemHeader(AISubsystemBase subsystem)
        {
            string initLabel = subsystem.IsInitialized ? "READY" : "PENDING";
            string tickLabel = subsystem.TickMode == AITickMode.None ? "NO-TICK" : subsystem.TickMode.ToString().ToUpperInvariant();
            return $"{subsystem.SubsystemName}    [{initLabel}]    [{tickLabel}]    Components: {subsystem.Components.Count}";
        }

        private static string BuildComponentHeader(AIComponentBase component)
        {
            string bindingLabel = component.IsPrimaryBinding ? "PRIMARY" : "SECONDARY";
            string stateLabel = component.IsInitialized ? "READY" : "PENDING";
            return $"{component.GetType().Name}    [{bindingLabel}]    [{stateLabel}]";
        }

        private static bool IsSimpleType(Type type)
        {
            return type.IsPrimitive
                || type.IsEnum
                || type == typeof(string)
                || type == typeof(decimal);
        }

        private static void DrawReadOnlyField(string label, string value)
        {
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.TextField(label, value);
            }
        }

        private void EnsureStyles()
        {
            if (m_titleStyle != null)
            {
                return;
            }

            m_titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 14
            };

            m_sectionStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 12
            };
        }
    }
}
