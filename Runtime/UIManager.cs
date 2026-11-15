#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RafosDev.UI
{
    public class UIManager
    {
        private readonly Camera _mainUICamera;
        private readonly Transform _root;
        private readonly UIDatabase _database;
        private readonly Dictionary<Type, List<BaseView>> _views = new();
        private int _layerOrder;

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
            if (!_views.ContainsKey(typeof(T)))
            {
                if (!_database.TryGetView(out T? viewPrefab))
                {
                    Debug.LogError("No view found for type " + typeof(T));
                    return null;
                }

                _views[typeof(T)] = new List<BaseView>();
                T newView = InstantiateUI(viewPrefab, _root);
                newView.IsActive = true;
                newView.SetMainCamera(_mainUICamera);
                _views[typeof(T)].Add(newView);
                return newView;
            }

            foreach (BaseView view in _views[typeof(T)])
            {
                if (view.IsActive)
                {
                    continue;
                }

                view.IsActive = true;
                return view as T;
            }

            if (!_database.TryGetView(out T? addPrefab))
            {
                Debug.LogError("No view found for type " + typeof(T));
                return null;
            }

            T addView = InstantiateUI(addPrefab, _root);
            addView.IsActive = true;
            addView.SetMainCamera(_mainUICamera);
            _views[typeof(T)].Add(addView);
            return addView;
        }

        public void Release(BaseView view)
        {
            Type viewType = view.GetType();
            if (!_views.TryGetValue(viewType, out var currentView))
            {
                Debug.LogWarning($"View not found for type {viewType}");
                return;
            }

            int index = currentView.IndexOf(view);
            if (index < 0)
            {
                Debug.LogWarning($"View not found in pool for type {viewType}");
                return;
            }

            view.ResetView();
            currentView[index] = view;
        }

        private T InstantiateUI<T>(T prefab, Transform parent) where T : BaseView
        {
            T newView = UnityEngine.Object.Instantiate(prefab, Vector3.zero, Quaternion.identity, parent);
            newView.SetUIManager(this);
            newView.IsActive = true;
            newView.SetMainCamera(_mainUICamera);
            return newView;
        }
    }
}