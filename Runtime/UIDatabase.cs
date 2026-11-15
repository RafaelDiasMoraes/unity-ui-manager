#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RafaelDiasMoraes.UI
{
    [CreateAssetMenu(fileName = "UIDatabase", menuName = "UI Manager/UI Database")]
    public sealed class UIDatabase : ScriptableObject
    {
        [SerializeField, Tooltip("One prefab per concrete BaseView type. First registration wins on duplicates.")]
        private List<BaseView> _viewList = new();
        private readonly Dictionary<Type, BaseView> _views = new();

        private void OnEnable()
        {
            Rebuild();
        }

        private void OnValidate()
        {
            Rebuild();
        }

        [ContextMenu("Rebuild Lookup")]
        public void Rebuild()
        {
            _views.Clear();
            if (_viewList == null)
            {
                return;
            }

            foreach (BaseView view in _viewList)
            {
                if (view == null)
                {
                    continue;
                }

                Type type = view.GetType();
                if (!_views.ContainsKey(type))
                {
                    _views.Add(type, view);
                }
            }
        }

        public bool TryGetView<T>(out T? view) where T : BaseView
        {
            if (_views.TryGetValue(typeof(T), out BaseView? registered) && registered != null && registered is T typed)
            {
                view = typed;
                return true;
            }

            view = null;
            return false;
        }
    }
}
