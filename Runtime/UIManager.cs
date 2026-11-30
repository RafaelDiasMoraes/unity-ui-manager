#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if UI_MANAGER_ADDRESSABLES
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
#endif

namespace RafosDev.UI
{
    public class UIManager : IDisposable
    {
        private readonly Camera _mainUICamera;
        private readonly Transform _root;
        private readonly UIDatabase _database;
        private readonly Dictionary<Type, List<(BaseView View, Action Destroy)>> _views = new();
        private int _layerOrder;
        private bool _disposed;

        public UIManager(Transform root, UIDatabase database, Camera mainUICamera, EventSystem eventSystem)
        {
            _root = root;
            _database = database;
            _mainUICamera = mainUICamera;
            EventSystem = eventSystem;
        }

        public EventSystem EventSystem { get; }
        public int LayerOrder => _layerOrder++;

        public T? GetView<T>() where T : BaseView
        {
            ThrowIfDisposed();
            Type viewType = typeof(T);
            if (!_views.TryGetValue(viewType, out var pool))
            {
                pool = new List<(BaseView View, Action Destroy)>();
                _views.Add(viewType, pool);
            }

            for (int index = pool.Count - 1; index >= 0; index--)
            {
                var pooledView = pool[index];
                if (pooledView.View == null)
                {
                    pool.RemoveAt(index);
                    pooledView.Destroy();
                }
            }

            foreach (var pooledView in pool)
            {
                if (!pooledView.View.IsActive)
                {
                    pooledView.View.IsActive = true;
                    return (T)pooledView.View;
                }
            }

            if (!_database.TryGetEntry(viewType, out UIDatabase.ViewEntry? entry))
            {
                Debug.LogError($"No UIDatabase entry found for {viewType.FullName}.", _database);
                return null;
            }

            if (CreateView<T>(entry) is not { } created)
            {
                return null;
            }

            try
            {
                ThrowIfDisposed();
                BaseView view = created.View;
                view.SetUIManager(this);
                view.IsActive = true;
                view.SetMainCamera(_mainUICamera);
                pool.Add(created);
                return (T)view;
            }
            catch
            {
                created.Destroy();
                throw;
            }
        }

        public void Release(BaseView view)
        {
            if (_disposed)
            {
                return;
            }

            Type viewType = view.GetType();
            if (!_views.TryGetValue(viewType, out var currentView))
            {
                Debug.LogWarning($"View not found for type {viewType}");
                return;
            }

            if (!currentView.Exists(pooledView => pooledView.View == view))
            {
                Debug.LogWarning($"View not found in pool for type {viewType}");
                return;
            }

            view.ResetView();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            foreach (var pool in _views.Values)
            {
                foreach (var pooledView in pool)
                {
                    pooledView.Destroy();
                }
            }

            _views.Clear();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(UIManager));
            }
        }

        private (BaseView View, Action Destroy)? CreateView<T>(UIDatabase.ViewEntry entry) where T : BaseView
        {
            Type viewType = typeof(T);
#if UI_MANAGER_ADDRESSABLES
            if (string.IsNullOrWhiteSpace(entry.Address))
            {
                Debug.LogError($"No Addressables address configured for {viewType.FullName}.", _database);
                return null;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            Debug.LogError("Synchronous Addressables UI loading is unavailable on WebGL.", _database);
            return null;
#else
            var handle = Addressables.InstantiateAsync(entry.Address, Vector3.zero, Quaternion.identity, _root, trackHandle: false);
            bool ownershipTransferred = false;
            try
            {
                GameObject instance = handle.WaitForCompletion();
                if (handle.Status != AsyncOperationStatus.Succeeded || instance == null)
                {
                    Debug.LogError($"Could not load Addressables prefab '{entry.Address}' for {viewType.FullName}. {handle.OperationException}", _database);
                    return null;
                }

                if (instance.GetComponent(viewType) is not T view || view.GetType() != viewType)
                {
                    Debug.LogError($"Addressables prefab '{entry.Address}' must have a {viewType.FullName} component on its root.", _database);
                    return null;
                }

                ownershipTransferred = true;
                return (view, () => ReleaseInstance(handle));
            }
            finally
            {
                if (!ownershipTransferred && handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
#endif
#else
            if (string.IsNullOrWhiteSpace(entry.ResourcesPath))
            {
                Debug.LogError($"No Resources path configured for {viewType.FullName}.", _database);
                return null;
            }

            GameObject prefab = Resources.Load<GameObject>(entry.ResourcesPath);
            if (prefab == null)
            {
                Debug.LogError($"Could not load Resources prefab '{entry.ResourcesPath}' for {viewType.FullName}.", _database);
                return null;
            }

            if (prefab.GetComponent(viewType) is not T view || view.GetType() != viewType)
            {
                Debug.LogError($"Resources prefab '{entry.ResourcesPath}' must have a {viewType.FullName} component on its root.", _database);
                return null;
            }

            T instance = UnityEngine.Object.Instantiate(view, Vector3.zero, Quaternion.identity, _root);
            GameObject instanceObject = instance.gameObject;
            return (instance, () => DestroyResourcesView(instanceObject));
#endif
        }

#if UI_MANAGER_ADDRESSABLES
        private static void ReleaseInstance(AsyncOperationHandle<GameObject> handle)
        {
            if (handle.IsValid())
            {
                Addressables.ReleaseInstance(handle);
            }
        }
#else
        private static void DestroyResourcesView(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(instance);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }
#endif
    }
}
