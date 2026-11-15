#nullable enable
namespace RafosDev.UI
{
    public class BaseViewController<T> where T : BaseView
    {
        private readonly UIManager _uiManager;
        protected T? View { get; set; }

        public BaseViewController(UIManager uiManager)
        {
            _uiManager = uiManager;
        }

        protected T? CreateView()
        {
            T? view = _uiManager.GetView<T>();
            if (view == null)
            {
                return null;
            }

            View = view;
            return View;
        }
    }
}