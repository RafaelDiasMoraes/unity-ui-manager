#nullable enable
using System;
using UnityEngine;
using UnityEngine.UI;

namespace RafaelDiasMoraes.UI.Samples
{
    public sealed class SampleMenuView : BaseView
    {
        [SerializeField, Tooltip("Assign a standard uGUI button that opens the child dialog.")]
        private Button? _dialogButton;
        public event Action? DialogRequested;

        public override void OpenView()
        {
            if (IsOpen)
            {
                return;
            }

            base.OpenView();
            if (_dialogButton != null)
            {
                _dialogButton.onClick.AddListener(RequestDialog);
            }
        }

        public override void CloseView()
        {
            if (_dialogButton != null)
            {
                _dialogButton.onClick.RemoveListener(RequestDialog);
            }

            base.CloseView();
        }

        public override void ResetView()
        {
            DialogRequested = null;
            base.ResetView();
        }

        private void RequestDialog()
        {
            DialogRequested?.Invoke();
        }
    }
}
