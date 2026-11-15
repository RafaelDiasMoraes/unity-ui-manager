#nullable enable
using UnityEngine;

namespace RafaelDiasMoraes.UI.Samples
{
    public sealed class SampleMenuController : BaseViewController<SampleMenuView>
    {
        private readonly SampleDialogController _dialog;
        private GameObject? _previousSelection;

        public SampleMenuController(UIManager uiManager) : base(uiManager)
        {
            _dialog = new SampleDialogController(uiManager);
            _dialog.Closed += RestoreParent;
        }

        protected override void OnViewCreated(SampleMenuView view)
        {
            view.DialogRequested += OpenDialog;
        }

        protected override void OnViewClosing(SampleMenuView view)
        {
            view.DialogRequested -= OpenDialog;
            _previousSelection = null;
        }

        protected override void CloseChildren()
        {
            _dialog.CloseView();
        }

        protected override void OnDisposed()
        {
            _dialog.Closed -= RestoreParent;
            _dialog.Dispose();
        }

        private void OpenDialog()
        {
            if (View == null || _dialog.IsOpen)
            {
                return;
            }

            if (UIManager.EventSystem != null)
            {
                _previousSelection = UIManager.EventSystem.currentSelectedGameObject;
            }

            View.SetInteractable(false);
            try
            {
                if (!_dialog.OpenView())
                {
                    RestoreParent();
                }
            }
            catch
            {
                RestoreParent();
                throw;
            }
        }

        private void RestoreParent()
        {
            GameObject? previousSelection = _previousSelection;
            _previousSelection = null;
            if (View == null)
            {
                return;
            }

            View.SetInteractable(true);
            if (UIManager.EventSystem != null && previousSelection != null && previousSelection.activeInHierarchy)
            {
                UIManager.EventSystem.SetSelectedGameObject(previousSelection);
            }
        }
    }

    internal sealed class SampleDialogController : BaseViewController<SampleDialogView>
    {
        public SampleDialogController(UIManager uiManager) : base(uiManager)
        {
        }

        protected override void OnViewCreated(SampleDialogView view)
        {
            view.CloseRequested += CloseView;
        }

        protected override void OnViewClosing(SampleDialogView view)
        {
            view.CloseRequested -= CloseView;
        }
    }
}
