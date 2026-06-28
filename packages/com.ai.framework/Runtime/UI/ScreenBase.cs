using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AI.Assets;
using AI.Event;
using AI.UI;
using UnityEngine;

namespace AI.Framework.UI
{
    public abstract class ScreenBase
    {
        private readonly List<AIEventSubscription> m_eventSubscriptions = new List<AIEventSubscription>();
        private readonly List<SubPanelBase> m_subPanels = new List<SubPanelBase>();

        public UIScreenContext Context { get; private set; }

        public UIScreenDescriptor Descriptor { get; private set; }

        public UIScreenHandle Handle { get; private set; }

        public UIPanelState State { get; protected set; }

        public bool IsLoaded => State >= UIPanelState.Loaded && State != UIPanelState.Destroyed && State != UIPanelState.Failed;

        internal async Task InternalInitializeAsync(UIScreenContext context, CancellationToken cancellationToken)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
            Descriptor = context.Descriptor;
            Handle = context.Handle;
            State = UIPanelState.Initialized;
            OnInit();
            await InternalLoadAsync(cancellationToken);
        }

        internal async Task InternalOpenAsync(UIScreenArgs args, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Publish(new UIScreenOpeningEvent(Handle, Descriptor.ScreenType, Descriptor.AssetKey));
            State = UIPanelState.Opening;
            SetPanelVisible(true);
            OnRegisterEvents();
            OnOpen(args ?? UIScreenArgs.Empty);
            State = UIPanelState.Opened;
            Publish(new UIScreenOpenedEvent(Handle, Descriptor.ScreenType, Descriptor.AssetKey));
            await Task.CompletedTask;
        }

        internal async Task InternalCloseAsync()
        {
            if (State == UIPanelState.Closed || State == UIPanelState.Destroyed)
            {
                return;
            }

            Publish(new UIScreenClosingEvent(Handle, Descriptor.ScreenType, Descriptor.AssetKey));
            State = UIPanelState.Closing;
            OnClose();
            ReleaseTrackedSubscriptions();
            SetPanelVisible(false);
            State = UIPanelState.Closed;
            Publish(new UIScreenClosedEvent(Handle, Descriptor.ScreenType, Descriptor.AssetKey));
            await Task.CompletedTask;
        }

        internal async Task InternalDestroyAsync()
        {
            if (State == UIPanelState.Destroyed)
            {
                return;
            }

            await InternalCloseAsync();
            DestroySubPanels();
            OnDestroy();
            DestroyPanelAndReleaseAsset();
            State = UIPanelState.Destroyed;
        }

        protected AIEventSubscription TrackEvent(AIEventSubscription subscription)
        {
            if (subscription != null)
            {
                m_eventSubscriptions.Add(subscription);
            }

            return subscription;
        }

        protected AIEventSubscription SubscribeEvent<TEvent>(AIEventHandler<TEvent> handler)
            where TEvent : struct
        {
            if (Context?.Events == null)
            {
                return null;
            }

            return TrackEvent(Context.Events.Subscribe(handler, GetType().Name));
        }

        protected TSubPanel RegisterSubPanel<TSubPanel>(TSubPanel panel)
            where TSubPanel : SubPanelBase
        {
            if (panel == null)
            {
                throw new ArgumentNullException(nameof(panel));
            }

            panel.SetParentScreen(this);
            m_subPanels.Add(panel);
            OnChildPanelLoaded(panel);
            return panel;
        }

        protected virtual void OnInit()
        {
        }

        protected virtual void OnLoadStart()
        {
        }

        protected virtual void OnScreenLoadSuccess()
        {
        }

        protected virtual void OnRegisterEvents()
        {
        }

        protected virtual void OnOpen(UIScreenArgs args)
        {
        }

        protected virtual void OnRefresh()
        {
        }

        protected virtual void OnClose()
        {
        }

        protected virtual void OnDestroy()
        {
        }

        protected virtual void OnChildPanelLoaded(SubPanelBase panel)
        {
        }

        protected abstract Task InternalLoadAsync(CancellationToken cancellationToken);

        protected abstract void SetPanelVisible(bool visible);

        protected abstract void DestroyPanelAndReleaseAsset();

        private void ReleaseTrackedSubscriptions()
        {
            for (int i = 0; i < m_eventSubscriptions.Count; i++)
            {
                m_eventSubscriptions[i].Dispose();
            }

            m_eventSubscriptions.Clear();
        }

        private void DestroySubPanels()
        {
            for (int i = 0; i < m_subPanels.Count; i++)
            {
                SubPanelBase subPanel = m_subPanels[i];
                if (subPanel != null)
                {
                    UnityEngine.Object.Destroy(subPanel.gameObject);
                }
            }

            m_subPanels.Clear();
        }

        private void Publish<TEvent>(in TEvent eventData)
            where TEvent : struct
        {
            Context?.Events?.Publish(in eventData);
        }
    }

    public abstract class ScreenBase<TPanel> : ScreenBase
        where TPanel : PanelBase
    {
        private AIAssetHandle<GameObject> m_prefabHandle;
        private GameObject m_panelInstance;

        public TPanel Panel { get; private set; }

        protected override async Task InternalLoadAsync(CancellationToken cancellationToken)
        {
            if (IsLoaded)
            {
                return;
            }

            State = UIPanelState.Loading;
            OnLoadStart();
            m_prefabHandle = await Context.Assets.LoadAsync<GameObject>(Descriptor.AssetKey, cancellationToken);
            m_panelInstance = UnityEngine.Object.Instantiate(m_prefabHandle.Asset, Context.LayerRoot, false);
            Panel = m_panelInstance.GetComponent<TPanel>();
            if (Panel == null)
            {
                Panel = m_panelInstance.GetComponentInChildren<TPanel>(true);
            }

            if (Panel == null)
            {
                DestroyPanelAndReleaseAsset();
                State = UIPanelState.Failed;
                throw new InvalidOperationException($"{Descriptor.AssetKey} does not contain panel {typeof(TPanel).FullName}.");
            }

            Panel.ValidateBindings();
            State = UIPanelState.Loaded;
            OnScreenLoadSuccess();
        }

        protected override void SetPanelVisible(bool visible)
        {
            if (Panel != null)
            {
                Panel.SetVisible(visible);
            }
        }

        protected override void DestroyPanelAndReleaseAsset()
        {
            if (m_panelInstance != null)
            {
                UnityEngine.Object.Destroy(m_panelInstance);
                m_panelInstance = null;
                Panel = null;
            }

            if (m_prefabHandle.IsValid)
            {
                Context.Assets.Release(m_prefabHandle);
                m_prefabHandle = default;
            }
        }
    }
}
