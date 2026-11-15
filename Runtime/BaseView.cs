#nullable enable
using UnityEngine;

namespace RafosDev.UI
{
    public class BaseView : MonoBehaviour
    {
        [SerializeField] private Canvas _canvas = null!;
        [SerializeField] protected CanvasGroup CanvasGroup = null!;
        private UIManager? _uiManager;
        public bool IsActive;

        public virtual void OpenView()
        {
            CanvasGroup.alpha = 1;
            CanvasGroup.blocksRaycasts = true;
            CanvasGroup.interactable = true;
            _canvas.sortingOrder = _uiManager!.LayerOrder;
        }

        public virtual void CloseView()
        {
            CanvasGroup.alpha = 0;
            CanvasGroup.blocksRaycasts = false;
            CanvasGroup.interactable = false;
            _uiManager!.Release(this);
        }

        public virtual void ResetView()
        {
            IsActive = false;
        }

        internal void SetUIManager(UIManager uiManager)
        {
            _uiManager = uiManager;
        }

        public void SetMainCamera(Camera camera)
        {
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = camera;
        }
    }
}