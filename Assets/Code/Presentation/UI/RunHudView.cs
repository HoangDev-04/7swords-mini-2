using Code.Presentation.Run;
using Framework.Domain.Contracts;
using Loxodon.Framework.Binding;
using Loxodon.Framework.Binding.Builder;
using Loxodon.Framework.Views;
using Reflex.Attributes;
using TMPro;
using UnityEngine;

namespace Code.Presentation.UI
{
    public sealed class RunHudView : UIView
    {
        [Inject] private IEventBus _eventBus = null!;

        [SerializeField] private RunTimer _timer = null!;

        public TMP_Text timerLabel = null!;
        public TMP_Text soldierLabel = null!;

        private RunHudViewModel _viewModel = null!;

        protected override void Start()
        {
            _viewModel = new RunHudViewModel(_eventBus);
            this.SetDataContext(_viewModel);

            BindingSet<RunHudView, RunHudViewModel> bindingSet = this.CreateBindingSet<RunHudView, RunHudViewModel>();
            bindingSet.Bind(timerLabel).For(v => v.text).To(vm => vm.TimeText).OneWay();
            bindingSet.Bind(soldierLabel).For(v => v.text).To(vm => vm.SoldierText).OneWay();
            bindingSet.Build();

            var squad = FindFirstObjectByType<Soldier.SoldierSquad>();
            if (squad != null)
            {
                _viewModel.SoldierText = "Soldiers: " + squad.Count;
            }
        }

        private void Update()
        {
            _viewModel.TimeText = Mathf.CeilToInt(_timer.Remaining).ToString() + " seconds";
        }
    }
}
