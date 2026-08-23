using System.ComponentModel;
using Loxodon.Framework.Binding;
using Loxodon.Framework.Binding.Builder;
using Loxodon.Framework.Views;
using Reflex.Attributes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Code.Presentation.UI
{
    public sealed class PauseView : UIView
    {
        [Inject] private PauseViewModel _viewModel = null!;

        public GameObject panel = null!;
        public Button resumeButton = null!;
        [SerializeField] private InputActionReference _pauseAction = null!;

        private CanvasGroup _group = null!;

        protected override void Start()
        {
            _group = GetComponent<CanvasGroup>();
            this.SetDataContext(_viewModel);

            BindingSet<PauseView, PauseViewModel> bindingSet = this.CreateBindingSet<PauseView, PauseViewModel>();
            bindingSet.Bind(resumeButton).For(v => v.onClick).To(vm => vm.ResumeCommand);
            bindingSet.Build();

            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            UpdateVisibility();
        }

        protected override void OnDestroy()
        {
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            }

            _viewModel?.Dispose();
            base.OnDestroy();
        }

        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PauseViewModel.IsVisible))
            {
                UpdateVisibility();
            }
        }

        private void UpdateVisibility()
        {
            // ponytail: keep host GO active so ESC InputAction stays enabled; toggle visibility via CanvasGroup (native platform feature).
            bool visible = _viewModel.IsVisible;
            _group.alpha = visible ? 1f : 0f;
            _group.interactable = visible;
            _group.blocksRaycasts = visible;
        }

        private void OnPausePerformed(InputAction.CallbackContext context)
        {
            if (_viewModel != null)
            {
                _viewModel.RequestToggle();
            }
        }

        private void OnEnable()
        {
            _pauseAction.action.performed += OnPausePerformed;
            _pauseAction.action.Enable();
        }

        private void OnDisable()
        {
            _pauseAction.action.performed -= OnPausePerformed;
            _pauseAction.action.Disable();
        }
    }
}
