using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AI.Core.Subsystem
{
    public abstract class AISubsystemBase : IAISubsystem
    {
        private readonly List<AIComponentBase> m_components = new List<AIComponentBase>();
        private readonly AISubsystemMessageBus m_messageBus = new AISubsystemMessageBus();

        public string SubsystemName { get; private set; }

        public int Priority { get; private set; }

        public bool AutoInitialize { get; private set; }

        public bool IsInitialized { get; private set; }

        public bool IsStarted { get; private set; }

        public AISubsystemPhase Phase { get; private set; }

        public virtual AITickMode TickMode => AITickMode.None;

        public IReadOnlyList<AIComponentBase> Components => m_components;

        public AISubsystemContext Context { get; private set; }

        internal void ConfigureSubsystem(AISubsystemContext context, AISubsystemAttribute attribute)
        {
            Context = context;
            Priority = attribute == null ? 0 : attribute.Priority;
            AutoInitialize = attribute == null || attribute.AutoInitialize;
            Phase = attribute == null ? AISubsystemPhase.Core : attribute.Phase;
            SubsystemName = GetType().Name;
            OnConfigure();
        }

        internal void AttachComponent(AIComponentBase component, bool isPrimaryBinding)
        {
            RegisterComponent(component, isPrimaryBinding);
        }

        internal void InitializeSubsystem()
        {
            if (IsInitialized)
            {
                return;
            }

            for (int index = 0; index < m_components.Count; index++)
            {
                m_components[index].InitializeComponent();
            }

            OnInitialize();
            IsInitialized = true;
        }

        internal void StartSubsystem()
        {
            if (!IsInitialized || IsStarted)
            {
                return;
            }

            OnStart();
            IsStarted = true;
        }

        internal void ShutdownSubsystem()
        {
            if (!IsInitialized)
            {
                return;
            }

            OnShutdown();
            for (int index = m_components.Count - 1; index >= 0; index--)
            {
                m_components[index].ShutdownComponent();
            }

            IsInitialized = false;
            IsStarted = false;
            m_messageBus.Clear();
        }

        internal IDisposable SubscribeInternal<T>(Action<T> handler)
        {
            return m_messageBus.Subscribe(handler);
        }

        internal void PublishInternal<T>(T message)
        {
            m_messageBus.Publish(message);
        }

        internal void ExecuteUpdate(float deltaTime)
        {
            OnUpdate(deltaTime);
        }

        internal void ExecuteLateUpdate(float deltaTime)
        {
            OnLateUpdate(deltaTime);
        }

        internal void ExecuteFixedUpdate(float deltaTime)
        {
            OnFixedUpdate(deltaTime);
        }

        public T GetComponent<T>()
            where T : AIComponentBase
        {
            for (int index = 0; index < m_components.Count; index++)
            {
                if (m_components[index] is T component)
                {
                    return component;
                }
            }

            return null;
        }

        public IReadOnlyList<T> GetComponents<T>()
            where T : AIComponentBase
        {
            return m_components.OfType<T>().ToArray();
        }

        public T GetRequiredComponent<T>()
            where T : AIComponentBase
        {
            T component = GetComponent<T>();
            if (component == null)
            {
                throw new InvalidOperationException($"{SubsystemName} requires component {typeof(T).Name}, but it was not registered.");
            }

            return component;
        }

        public void RegisterComponent(AIComponentBase component, bool isPrimaryBinding = true)
        {
            if (component == null)
            {
                throw new ArgumentNullException(nameof(component));
            }

            if (m_components.Contains(component))
            {
                return;
            }

            component.Bind(this, Context, isPrimaryBinding);
            m_components.Add(component);

            if (IsInitialized)
            {
                component.InitializeComponent();
            }
        }

        public AIComponentBase RegisterComponent(Type componentType, bool isPrimaryBinding = true)
        {
            if (componentType == null)
            {
                throw new ArgumentNullException(nameof(componentType));
            }

            if (!typeof(AIComponentBase).IsAssignableFrom(componentType) || componentType.IsAbstract)
            {
                throw new InvalidOperationException($"Unsupported component type: {componentType}.");
            }

            AIComponentBase component = (AIComponentBase)Activator.CreateInstance(componentType);
            RegisterComponent(component, isPrimaryBinding);
            return component;
        }

        public T RegisterComponent<T>(bool isPrimaryBinding = true)
            where T : AIComponentBase, new()
        {
            T component = new T();
            RegisterComponent(component, isPrimaryBinding);
            return component;
        }

        public bool RemoveComponent(AIComponentBase component)
        {
            if (component == null)
            {
                return false;
            }

            if (!m_components.Remove(component))
            {
                return false;
            }

            if (component.IsInitialized)
            {
                component.ShutdownComponent();
            }

            return true;
        }

        protected T GetSubsystem<T>()
            where T : AISubsystemBase
        {
            return Context.GetSubsystem<T>();
        }

        protected IDisposable Subscribe<T>(Action<T> handler)
        {
            return m_messageBus.Subscribe(handler);
        }

        protected void Publish<T>(T message)
        {
            m_messageBus.Publish(message);
        }

        protected void LogInfo(string message)
        {
            Debug.Log($"[{SubsystemName}] {message}");
        }

        protected void LogWarning(string message)
        {
            Debug.LogWarning($"[{SubsystemName}] {message}");
        }

        protected void LogError(string message)
        {
            Debug.LogError($"[{SubsystemName}] {message}");
        }

        protected virtual void OnConfigure()
        {
        }

        protected virtual void OnInitialize()
        {
        }

        protected virtual void OnStart()
        {
        }

        protected virtual void OnUpdate(float deltaTime)
        {
        }

        protected virtual void OnLateUpdate(float deltaTime)
        {
        }

        protected virtual void OnFixedUpdate(float deltaTime)
        {
        }

        protected virtual void OnShutdown()
        {
        }
    }
}
