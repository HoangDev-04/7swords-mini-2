using Code.Domain.Events;
using Code.Presentation.Animation;
using Framework.Domain.Contracts;
using Reflex.Attributes;
using UnityEngine;

namespace Code.Presentation.Run
{
    public sealed class RunSession : MonoBehaviour
    {
        [Inject] private IEventBus _eventBus = null!;

        public void StartRun()
        {
            _eventBus.Publish(new RunStarted());
        }
    }
}
