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
        [Serializable]
        internal sealed class ViewEntry
        {
            [SerializeField, Tooltip("Full C# type name, including its namespace.")]
            private string _viewType = "";
            internal string ViewType => _viewType;

#if UI_MANAGER_ADDRESSABLES
            [SerializeField, Tooltip("Address of the prefab in Addressables.")]
            private string _address = "";

            internal string Address => _address;
#else
            [SerializeField, Tooltip("Path relative to a Resources folder, without the file extension.")]
            private string _resourcesPath = "";

            internal string ResourcesPath => _resourcesPath;
#endif
        }

        [SerializeField] private List<ViewEntry> _entries = new();

        internal bool TryGetEntry(Type viewType, [NotNullWhen(true)] out ViewEntry? entry)
        {
            foreach (ViewEntry candidate in _entries)
            {
                if (candidate != null && candidate.ViewType == viewType.FullName)
                {
                    entry = candidate;
                    return true;
                }
            }

            entry = null;
            return false;
        }
    }
}
