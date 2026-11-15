#nullable enable
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RafaelDiasMoraes.UI
{
    [RequireComponent(typeof(Canvas), typeof(CanvasGroup))]
    public class BaseView : MonoBehaviour
    {
        [SerializeField, Tooltip("Canvas on this view's root. Falls back to the root component.")]
        private Canvas? _canvas;
        [SerializeField, Tooltip("CanvasGroup controlling this view. Falls back to the root component.")]
        private CanvasGroup? _canvasGroup;
        private Func<int>? _nextSortingOrder;

        /// <summary>True while checked out, including before OpenView. Only the manager changes this.</summary>
        public bool IsActive { get; internal set; }
        public bool IsOpen { get; private set; }
        protected EventSystem? EventSystem { get; private set; }

        public virtual void OpenView()
        {
            if (!IsActive || _nextSortingOrder == null)
            {
                throw new InvalidOperationException("Acquire this view from UIManager before opening it.");
            }

            if (IsOpen)
            {
                return;
            }

            ResolveReferences();
            _canvas!.sortingOrder = _nextSortingOrder();
            IsOpen = true;
            gameObject.SetActive(true);
            _canvasGroup!.alpha = 1;
            SetInteractable(true);
        }

        /// <summary>Presentation cleanup only. The controller/manager owns returning the lease.</summary>
        public virtual void CloseView()
        {
            Hide();
        }

        /// <summary>Override to clear transient content, callbacks, animations and owned resources.</summary>
        public virtual void ResetView()
        {
            Hide();
        }

        public void SetInteractable(bool interactable)
        {
            ResolveReferences();
            _canvasGroup!.interactable = interactable;
            _canvasGroup.blocksRaycasts = interactable;
        }

        public void SetMainCamera(Camera? camera)
        {
            ResolveReferences();
            if (camera != null)
            {
                _canvas!.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = camera;
            }
            // No camera: preserve the prefab's render mode and camera configuration.
        }

        internal void Initialize(Camera? camera, EventSystem? eventSystem, Func<int> nextSortingOrder)
        {
            ResolveReferences();
            EventSystem = eventSystem;
            _nextSortingOrder = nextSortingOrder;
            SetMainCamera(camera);
            Hide();
        }

        internal void Hide()
        {
            IsOpen = false;
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
        }

        private void ResolveReferences()
        {
            if (_canvas == null)
            {
                TryGetComponent(out _canvas);
            }

            if (_canvasGroup == null)
            {
                TryGetComponent(out _canvasGroup);
            }

            if (_canvas == null || _canvasGroup == null)
            {
                throw new InvalidOperationException($"{GetType().Name} requires a Canvas and CanvasGroup.");
            }
        }
    }
}
