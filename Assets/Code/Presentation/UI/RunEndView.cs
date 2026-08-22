using Code.Presentation.Run;
using Code.Presentation.Soldier;
using Framework.Domain.Contracts;
using Loxodon.Framework.Binding;
using Loxodon.Framework.Binding.Builder;
using Loxodon.Framework.Views;
using Reflex.Attributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Code.Presentation.UI
{
    public sealed class RunEndView : UIView
    {
        [Inject] private IEventBus _eventBus = null!;
        [SerializeField] private RunTimer _timer = null!;

        public GameObject panel = null!;
        public TMP_Text titleText = null!;
        public Button restartButton = null!;

        private RunEndViewModel _viewModel = null!;

        protected override void Start()
        {
            _viewModel = new RunEndViewModel(_eventBus);
            this.SetDataContext(_viewModel);

            BindingSet<RunEndView, RunEndViewModel> bindingSet = this.CreateBindingSet<RunEndView, RunEndViewModel>();
            bindingSet.Bind(panel).For(v => v.activeSelf).To(vm => vm.IsVisible).OneWay();
            bindingSet.Bind(titleText).For(v => v.text).To(vm => vm.Title).OneWay();
            bindingSet.Bind(restartButton).For(v => v.onClick).To(vm => vm.RestartCommand);
            bindingSet.Build();

            _timer.TimeUp += OnTimeUp;
            SoldierSquad.SquadWiped += OnSquadWiped;
            SoldierSquad.LeadDied += OnLeadDied;
        }

        protected override void OnDestroy()
        {
            if (_timer != null)
            {
                _timer.TimeUp -= OnTimeUp;
            }

            SoldierSquad.SquadWiped -= OnSquadWiped;
            SoldierSquad.LeadDied -= OnLeadDied;
            base.OnDestroy();
        }

        private void OnTimeUp()
        {
            _viewModel.ShowWin();
        }

        private void OnSquadWiped()
        {
            _viewModel.ShowLose();
        }

        private void OnLeadDied()
        {
            _viewModel.ShowLose();
        }
    }
}
