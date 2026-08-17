using Framework.Infrastructure.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Framework.Presentation.Demos
{
    /// <summary>Demo InputManager: cube di chuyển theo Move, Jump đổi màu, status UI hiện trạng thái action.</summary>
    public class DemoInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actionsAsset;

        private InputManager _input;
        private GameObject _cube;
        private Renderer _cubeRenderer;
        private Text _statusText;
        private float _jumpFlash;
        private GameObject _mobileControls;
        private Button _mobileToggleButton;

        private void Start()
        {
            _input = new InputManager(actionsAsset);
            _input.Enable();

            _cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _cube.name = "PlayerCube";
            _cube.transform.SetParent(transform);
            _cubeRenderer = _cube.GetComponent<Renderer>();
            _cubeRenderer.material.color = Color.cyan;

            Canvas canvas = DemoUiKit.EnsureCanvas("DemoUI");
            DemoUiKit.CreateText(canvas.transform, "Input Manager", new Vector2(0f, 300f), new Vector2(600f, 60f));
            _statusText = DemoUiKit.CreateText(canvas.transform, "", new Vector2(0f, 200f), new Vector2(900f, 60f));
            _mobileToggleButton = DemoUiKit.CreateButton(canvas.transform, "Mobile Controls: ON", new Vector2(0f, -80f), ToggleMobileControls);

            _mobileControls = MobileInputUI.Create();
        }

        private void ToggleMobileControls()
        {
            bool show = !_mobileControls.activeSelf;
            _mobileControls.SetActive(show);
            var label = _mobileToggleButton.GetComponentInChildren<Text>();
            label.text = show ? "Mobile Controls: ON" : "Mobile Controls: OFF";
        }

        private void Update()
        {
            var move = _input.ReadVector2("Move");
            var pos = _cube.transform.position;
            pos.x = Mathf.Clamp(pos.x + move.x * 5f * Time.deltaTime, -8f, 8f);
            pos.z = Mathf.Clamp(pos.z + move.y * 5f * Time.deltaTime, -8f, 8f);
            _cube.transform.position = pos;

            if (_input.WasPressedThisFrame("Jump"))
            {
                _cubeRenderer.material.color = Color.yellow;
                _jumpFlash = 0.3f;
            }

            if (_jumpFlash > 0f)
            {
                _jumpFlash -= Time.deltaTime;
                if (_jumpFlash <= 0f)
                {
                    _cubeRenderer.material.color = Color.cyan;
                }
            }

            _statusText.text = string.Format("Move: ({0:F2}, {1:F2}) | Jump: {2} | Interact: {3}",
                move.x, move.y, _input.IsPressed("Jump"), _input.IsPressed("Interact"));
        }

        private void OnDestroy()
        {
            if (_input != null)
            {
                _input.Dispose();
            }
        }
    }
}
