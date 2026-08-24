using System;
using Code.Application;
using Code.Presentation.Run;
using Code.Presentation.Soldier;
using Framework.Infrastructure.Input;
using Loxodon.Framework.Binding;
using Loxodon.Framework.Binding.Builder;
using Loxodon.Framework.Views;
using Reflex.Attributes;
using TMPro;
using UnityEngine;

namespace Code.Presentation.UI
{
    public sealed class RunEndView : UIView
    {
        [Inject] private RunEndViewModel _viewModel = null!;
        [Inject] private InputManager _input = null!;
        [SerializeField] private RunTimer _timer = null!;

        public GameObject panel = null!;
        public TMP_Text titleText = null!;

        private IDisposable? _restartSubscription;

        protected override void Start()
        {
            this.SetDataContext(_viewModel);

            BindingSet<RunEndView, RunEndViewModel> bindingSet = this.CreateBindingSet<RunEndView, RunEndViewModel>();
            bindingSet.Bind(panel).For(v => v.activeSelf).To(vm => vm.IsVisible).OneWay();
            bindingSet.Bind(titleText).For(v => v.text).To(vm => vm.Title).OneWay();
            bindingSet.Build();

            _timer.TimeUp += OnTimeUp;
            SoldierSquad.SquadWiped += OnSquadWiped;
            SoldierSquad.LeadDied += OnLeadDied;
            _restartSubscription = _input.Subscribe(Constants.INPUT_RESTART, _ => OnRestartInput());
        }

        protected override void OnDestroy()
        {
            _restartSubscription?.Dispose();
            if (_timer != null)
            {
                _timer.TimeUp -= OnTimeUp;
            }

            SoldierSquad.SquadWiped -= OnSquadWiped;
            SoldierSquad.LeadDied -= OnLeadDied;
            _viewModel?.Dispose();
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

        private void OnRestartInput()
        {
            if (_viewModel != null && _viewModel.IsVisible)
            {
                _viewModel.RestartCommand.Execute(null);
            }
        }
    }
}
