using System;
using Code.Application;
using Code.Presentation.Run;
using Framework.Infrastructure.Input;
using LitMotion;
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
        [Inject] private RunHudViewModel _viewModel = null!;
        [Inject] private InputManager _input = null!;

        [SerializeField] private RunTimer _timer = null!;
        [SerializeField] private GameObject _startPrompt = null!;

        public TMP_Text timerLabel = null!;
        public TMP_Text soldierLabel = null!;
        public TMP_Text countdownLabel = null!;

        private MotionHandle _countdownHandle;
        private IDisposable? _startSubscription;

        protected override void Start()
        {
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

            if (countdownLabel != null)
            {
                countdownLabel.gameObject.SetActive(false);
            }

            _startSubscription = _input.Subscribe(Constants.INPUT_START, _ => OnStartInput());
        }

        private void Update()
        {
            _viewModel.TimeText = Mathf.CeilToInt(_timer.Remaining).ToString() + " seconds";
        }

        public void ShowCountdown(string text)
        {
            if (countdownLabel == null)
            {
                return;
            }

            _countdownHandle.TryCancel();
            countdownLabel.text = text;
            countdownLabel.gameObject.SetActive(true);
            countdownLabel.rectTransform.localScale = Vector3.one * 0.8f;
            _countdownHandle = LMotion.Create(0.8f, 1f, 0.25f)
                .WithEase(Ease.OutBack)
                .Bind(x => countdownLabel.rectTransform.localScale = Vector3.one * x)
                .AddTo(gameObject);
        }

        public void HideCountdown()
        {
            _countdownHandle.TryCancel();
            if (countdownLabel != null)
            {
                countdownLabel.gameObject.SetActive(false);
            }
        }

        private void OnStartInput()
        {
            var session = FindFirstObjectByType<RunSession>();
            if (session != null)
            {
                session.StartRun();
            }

            if (_startPrompt != null)
            {
                _startPrompt.SetActive(false);
            }

            _startSubscription?.Dispose();
            _startSubscription = null;
        }

        protected override void OnDestroy()
        {
            _startSubscription?.Dispose();
            _countdownHandle.TryCancel();
            _viewModel?.Dispose();
            base.OnDestroy();
        }
    }
}
