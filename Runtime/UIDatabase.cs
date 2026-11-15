#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using UnityEngine;

namespace RafosDev.UI
{
    [CreateAssetMenu(fileName = "UIDatabase", menuName = "ScriptableObjects/UIDatabase", order = 1)]
    public class UIDatabase : ScriptableObject
    {
        [SerializeField] private List<BaseView>? viewList = new();
        private readonly Dictionary<Type, BaseView> _views = new();

        [ContextMenu("Reset UIDataBase")]
        private void OnEnable()
        {
            _views.Clear();
            if (viewList == null)
            {
                return;
            }

            foreach (BaseView view in viewList)
            {
                if (view == null)
                {
                    continue;
                }

                Type viewType = view.GetType();
                if (_views.ContainsKey(viewType))
                {
                    Debug.LogWarning($"Duplicate view found for {viewType}, skipping {view}");
                    continue;
                }

                _views.Add(view.GetType(), view);
            }
        }

        public bool TryGetView<T>([NotNullWhen(true)] out T? view) where T : BaseView
        {
            view = null;
            if (!_views.TryGetValue(typeof(T), out BaseView? viewInstance))
            {
                return false;
            }

            if (viewInstance is not T tView)
            {
                return false;
            }

            view = tView;
            return true;

        }
    }
}