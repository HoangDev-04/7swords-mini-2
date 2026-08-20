using Code.Presentation.Run;
using Loxodon.Framework.Binding;
using Loxodon.Framework.Binding.Builder;
using Loxodon.Framework.Views;
using TMPro;
using UnityEngine;

namespace Code.Presentation.UI
{
    public sealed class RunHudView : UIView
    {
        [SerializeField] private RunTimer _timer = null!;

        public TMP_Text timerLabel = null!;

        private RunHudViewModel _viewModel = null!;

        protected override void Start()
        {
            _viewModel = new RunHudViewModel();
            this.SetDataContext(_viewModel);

            BindingSet<RunHudView, RunHudViewModel> bindingSet = this.CreateBindingSet<RunHudView, RunHudViewModel>();
            bindingSet.Bind(timerLabel).For(v => v.text).To(vm => vm.TimeText).OneWay();
            bindingSet.Build();
        }

        private void Update()
        {
            _viewModel.TimeText = Mathf.CeilToInt(_timer.Remaining).ToString() + " seconds";
        }
    }
}
