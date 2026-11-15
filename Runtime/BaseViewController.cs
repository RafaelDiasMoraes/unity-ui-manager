#nullable enable
using System;

namespace RafaelDiasMoraes.UI
{
    /// <summary>Owns one view lease. Override hooks, not lifecycle methods, for balanced cleanup.</summary>
    public abstract class BaseViewController<T> : IDisposable where T : BaseView
    {
        private bool _isDisposed;

        protected BaseViewController(UIManager uiManager)
        {
            UIManager = uiManager ?? throw new ArgumentNullException(nameof(uiManager));
        }

        protected UIManager UIManager { get; }
        protected T? View { get; private set; }
        public bool IsOpen => View != null;
        public event Action? Closed;

        public bool OpenView()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            if (View != null)
            {
                return false;
            }

            T? view = CreateView();
            if (view == null)
            {
                return false;
            }

            try
            {
                OnViewCreated(view);
                view.OpenView();
                return true;
            }
            catch
            {
                CloseView();
                throw;
            }
        }

        protected T? CreateView()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            if (View == null)
            {
                View = UIManager.GetView<T>();
            }

            return View;
        }

        public void CloseView()
        {
            T? view = View;
            // Clear before child callbacks or Closed can synchronously reopen this controller.
            View = null;
            try
            {
                CloseChildren();
            }
            finally
            {
                if (view != null)
                {
                    try
                    {
                        OnViewClosing(view);
                    }
                    finally
                    {
                        UIManager.Release(view);
                    }
                }
            }

            if (view != null)
            {
                Closed?.Invoke();
            }
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            try
            {
                CloseView();
            }
            finally
            {
                try
                {
                    OnDisposed();
                }
                finally
                {
                    Closed = null;
                }
            }
        }

        protected virtual void OnViewCreated(T view)
        {
        }

        protected virtual void OnViewClosing(T view)
        {
        }

        protected virtual void CloseChildren()
        {
        }

        protected virtual void OnDisposed()
        {
        }
    }
}
