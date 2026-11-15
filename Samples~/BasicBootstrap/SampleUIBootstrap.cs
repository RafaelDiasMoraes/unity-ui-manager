#nullable enable
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RafaelDiasMoraes.UI.Samples
{
    /// <summary>Application-owned MonoBehaviour adapter; UIManager itself is an ordinary C# object.</summary>
    public sealed class SampleUIBootstrap : MonoBehaviour
    {
        [SerializeField, Tooltip("Parent for instantiated view prefabs.")]
        private Transform _root = null!;
        [SerializeField, Tooltip("Database containing SampleMenuView and SampleDialogView prefabs.")]
        private UIDatabase _database = null!;
        [SerializeField, Tooltip("Optional. Omit for Screen Space Overlay prefabs.")]
        private Camera? _camera;
        [SerializeField, Tooltip("Optional. Assign the scene EventSystem for selection/navigation.")]
        private EventSystem? _eventSystem;
        private UIManager? _uiManager;
        private SampleMenuController? _menu;

        private void OnEnable()
        {
            try
            {
                _uiManager = new UIManager(_root, _database, _camera, _eventSystem);
                _menu = new SampleMenuController(_uiManager);
                if (!_menu.OpenView())
                {
                    throw new InvalidOperationException("Register a SampleMenuView prefab in the UI database.");
                }
            }
            catch
            {
                Cleanup();
                throw;
            }
        }

        private void OnDisable()
        {
            Cleanup();
        }

        private void Cleanup()
        {
            SampleMenuController? menu = _menu;
            UIManager? manager = _uiManager;
            _menu = null;
            _uiManager = null;
            try
            {
                menu?.Dispose();
            }
            finally
            {
                manager?.Dispose();
            }
        }
    }
}
