using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Framework.Infrastructure.Input
{
    /// <summary>Game-agnostic wrapper over Unity Input System. Actions are referenced by name.</summary>
    public sealed class InputManager : IDisposable
    {
        public InputActionAsset Asset { get; }

        public InputManager(InputActionAsset asset)
        {
            Asset = asset ?? throw new ArgumentNullException(nameof(asset));
        }

        public void Enable() => Asset.Enable();

        public void Disable() => Asset.Disable();

        public void EnableMap(string mapName) => Asset.FindActionMap(mapName)?.Enable();

        public void DisableMap(string mapName) => Asset.FindActionMap(mapName)?.Disable();

        public InputAction FindAction(string actionName) => Asset.FindAction(actionName);

        public Vector2 ReadVector2(string actionName) => GetAction(actionName).ReadValue<Vector2>();

        public float ReadFloat(string actionName) => GetAction(actionName).ReadValue<float>();

        public bool IsPressed(string actionName) => GetAction(actionName).IsPressed();

        public bool WasPressedThisFrame(string actionName) => GetAction(actionName).WasPressedThisFrame();

        public bool WasReleasedThisFrame(string actionName) => GetAction(actionName).WasReleasedThisFrame();

        public IDisposable Subscribe(string actionName, Action<InputAction.CallbackContext> onPerformed)
        {
            var action = GetAction(actionName);
            action.performed += onPerformed;
            action.Enable();
            return new Unsubscriber(action, performed: onPerformed);
        }

        public IDisposable Subscribe(string actionName, Action<InputAction.CallbackContext> onStarted, Action<InputAction.CallbackContext> onCanceled)
        {
            var action = GetAction(actionName);
            action.started += onStarted;
            action.canceled += onCanceled;
            action.Enable();
            return new Unsubscriber(action, started: onStarted, canceled: onCanceled);
        }

        public void Dispose() => Disable();

        private InputAction GetAction(string actionName)
        {
            var action = Asset.FindAction(actionName);
            if (action == null)
            {
                throw new KeyNotFoundException($"Input action '{actionName}' not found in asset '{Asset.name}'.");
            }

            return action;
        }

        private sealed class Unsubscriber : IDisposable
        {
            private readonly InputAction _action;
            private readonly Action<InputAction.CallbackContext>? _performed;
            private readonly Action<InputAction.CallbackContext>? _started;
            private readonly Action<InputAction.CallbackContext>? _canceled;
            private bool _disposed;

            public Unsubscriber(
                InputAction action,
                Action<InputAction.CallbackContext>? performed = null,
                Action<InputAction.CallbackContext>? started = null,
                Action<InputAction.CallbackContext>? canceled = null)
            {
                _action = action;
                _performed = performed;
                _started = started;
                _canceled = canceled;
            }

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                if (_performed != null)
                {
                    _action.performed -= _performed;
                }

                if (_started != null)
                {
                    _action.started -= _started;
                }

                if (_canceled != null)
                {
                    _action.canceled -= _canceled;
                }
            }
        }
    }
}
