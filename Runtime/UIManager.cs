#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace RafaelDiasMoraes.UI
{
    /// <summary>Caller-owned, main-thread service. Owns instances, never its injected dependencies.</summary>
    public sealed class UIManager : IDisposable
    {
        private readonly Transform _root;
        private readonly UIDatabase _database;
        private readonly Camera? _camera;
        private readonly Dictionary<Type, List<BaseView>> _views = new();
        private int _layerOrder;
        private bool _isDisposed;

        public UIManager(Transform root, UIDatabase database, Camera? camera = null, EventSystem? eventSystem = null)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            if (database == null)
            {
                throw new ArgumentNullException(nameof(database));
            }

            _root = root;
            _database = database;
            _camera = camera;
            EventSystem = eventSystem;
        }

        public EventSystem? EventSystem { get; }
        public bool IsDisposed => _isDisposed;

        public T? GetView<T>() where T : BaseView
        {
            ThrowIfDisposed();
            if (_root == null || _database == null)
            {
                throw new InvalidOperationException("The UI root or database has been destroyed.");
            }

            if (!_views.TryGetValue(typeof(T), out List<BaseView>? pool))
            {
                pool = new List<BaseView>();
                _views.Add(typeof(T), pool);
            }

            for (int i = pool.Count - 1; i >= 0; i--)
            {
                BaseView view = pool[i];
                if (view == null)
                {
                    pool.RemoveAt(i);
                    continue;
                }

                if (!view.IsActive)
                {
                    view.IsActive = true;
                    return (T)view;
                }
            }

            if (!_database.TryGetView(out T? prefab))
            {
                return null;
            }

            T instance = Object.Instantiate(prefab!, _root, false);
            try
            {
                instance.Initialize(_camera, EventSystem, NextSortingOrder);
                instance.ResetView();
                instance.Hide();
                instance.gameObject.SetActive(false);
                instance.IsActive = true;
                pool.Add(instance);
                return instance;
            }
            catch
            {
                if (instance != null)
                {
                    Object.Destroy(instance.gameObject);
                }

                throw;
            }
        }

        /// <summary>Returns false for foreign, already released, or destroyed views; never adopts them.</summary>
        public bool Release(BaseView? view)
        {
            if (_isDisposed || view == null ||
                !_views.TryGetValue(view.GetType(), out List<BaseView>? pool) ||
                !pool.Contains(view) || !view.IsActive)
            {
                return false;
            }

            // Keep the lease active until all callbacks/reset work finishes, so it cannot be reused mid-close.
            try
            {
                view.CloseView();
                view.ResetView();
            }
            catch
            {
                pool.Remove(view);
                if (view != null)
                {
                    Object.Destroy(view.gameObject);
                }

                throw;
            }
            finally
            {
                if (view != null)
                {
                    view.Hide();
                    view.gameObject.SetActive(false);
                    view.IsActive = false;
                }
            }

            return true;
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            List<Exception>? errors = null;
            foreach (List<BaseView> pool in _views.Values)
            {
                foreach (BaseView view in pool)
                {
                    if (view == null)
                    {
                        continue;
                    }

                    try
                    {
                        if (view.IsActive)
                        {
                            view.CloseView();
                        }

                        view.ResetView();
                    }
                    catch (Exception exception)
                    {
                        (errors ??= new List<Exception>()).Add(exception);
                    }
                    finally
                    {
                        if (view != null)
                        {
                            view.Hide();
                            view.IsActive = false;
                            view.gameObject.SetActive(false);
                            Object.Destroy(view.gameObject);
                        }
                    }
                }
            }

            _views.Clear();
            if (errors != null)
            {
                throw new AggregateException("One or more views failed to clean up.", errors);
            }
        }

        private int NextSortingOrder()
        {
            return _layerOrder++;
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(UIManager));
            }
        }
    }
}
