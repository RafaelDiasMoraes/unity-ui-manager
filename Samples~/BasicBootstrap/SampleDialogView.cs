#nullable enable
using System;
using UnityEngine;
using UnityEngine.UI;

namespace RafaelDiasMoraes.UI.Samples
{
    public sealed class SampleDialogView : BaseView
    {
        [SerializeField, Tooltip("Assign a standard uGUI button that closes this dialog.")]
        private Button? _closeButton;
        public event Action? CloseRequested;

        public override void OpenView()
        {
            if (IsOpen)
            {
                return;
            }

            base.OpenView();
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(RequestClose);
                if (EventSystem != null)
                {
                    EventSystem.SetSelectedGameObject(_closeButton.gameObject);
                }
            }
        }

        public override void CloseView()
        {
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(RequestClose);
            }

            base.CloseView();
        }

        public override void ResetView()
        {
            CloseRequested = null;
            base.ResetView();
        }

        private void RequestClose()
        {
            CloseRequested?.Invoke();
        }
    }
}
