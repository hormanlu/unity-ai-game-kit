using System;

namespace AI.Core.Subsystem
{
    public abstract class AIComponentBase : IAIComponent
    {
        public AISubsystemBase Subsystem { get; private set; }

        public AISubsystemContext Context { get; private set; }

        public bool IsInitialized { get; private set; }

        public bool IsPrimaryBinding { get; private set; }

        internal void Bind(AISubsystemBase subsystem, AISubsystemContext context, bool isPrimaryBinding)
        {
            Subsystem = subsystem;
            Context = context;
            IsPrimaryBinding = isPrimaryBinding;
            OnBind();
        }

        internal void InitializeComponent()
        {
            if (IsInitialized)
            {
                return;
            }

            OnInitialize();
            IsInitialized = true;
        }

        internal void ShutdownComponent()
        {
            if (!IsInitialized)
            {
                return;
            }

            OnShutdown();
            IsInitialized = false;
        }

        protected virtual void OnBind()
        {
        }

        protected virtual void OnInitialize()
        {
        }

        protected virtual void OnShutdown()
        {
        }

        protected IDisposable SubscribeInternal<T>(Action<T> handler)
        {
            return Subsystem.SubscribeInternal(handler);
        }

        protected void PublishInternal<T>(T message)
        {
            Subsystem.PublishInternal(message);
        }

        protected T GetSiblingComponent<T>()
            where T : AIComponentBase
        {
            return Subsystem.GetComponent<T>();
        }

        protected T GetRequiredSiblingComponent<T>()
            where T : AIComponentBase
        {
            return Subsystem.GetRequiredComponent<T>();
        }
    }
}
