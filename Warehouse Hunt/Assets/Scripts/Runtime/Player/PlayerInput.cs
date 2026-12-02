using UnityEngine;
using UnityEngine.InputSystem;

namespace WarehouseHunt.Player
{
    /// <summary>Input actions defined in code (keyboard/mouse + gamepad). No asset dependency.</summary>
    public class PlayerInputActions
    {
        public readonly InputAction Move, Look, Jump, Sprint, Crouch, Interact, Flashlight, Pause, DebugStats;

        public PlayerInputActions()
        {
            Move = new InputAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Move.AddBinding("<Gamepad>/leftStick");

            Look = new InputAction("Look", InputActionType.Value, expectedControlType: "Vector2");
            Look.AddBinding("<Mouse>/delta");
            Look.AddBinding("<Gamepad>/rightStick").WithProcessor("scaleVector2(x=12,y=12)");

            Jump = new InputAction("Jump", InputActionType.Button);
            Jump.AddBinding("<Keyboard>/space");
            Jump.AddBinding("<Gamepad>/buttonSouth");

            Sprint = new InputAction("Sprint", InputActionType.Button);
            Sprint.AddBinding("<Keyboard>/leftShift");
            Sprint.AddBinding("<Gamepad>/leftStickPress");

            Crouch = new InputAction("Crouch", InputActionType.Button);
            Crouch.AddBinding("<Keyboard>/leftCtrl");
            Crouch.AddBinding("<Keyboard>/c");
            Crouch.AddBinding("<Gamepad>/buttonEast");

            Interact = new InputAction("Interact", InputActionType.Button);
            Interact.AddBinding("<Keyboard>/e");
            Interact.AddBinding("<Mouse>/leftButton");
            Interact.AddBinding("<Gamepad>/buttonWest");

            Flashlight = new InputAction("Flashlight", InputActionType.Button);
            Flashlight.AddBinding("<Keyboard>/f");
            Flashlight.AddBinding("<Gamepad>/dpad/up");

            Pause = new InputAction("Pause", InputActionType.Button);
            Pause.AddBinding("<Keyboard>/escape");
            Pause.AddBinding("<Gamepad>/start");

            DebugStats = new InputAction("DebugStats", InputActionType.Button);
            DebugStats.AddBinding("<Keyboard>/f3");
        }

        public void Enable()
        {
            Move.Enable(); Look.Enable(); Jump.Enable(); Sprint.Enable(); Crouch.Enable();
            Interact.Enable(); Flashlight.Enable(); Pause.Enable(); DebugStats.Enable();
        }

        public void Disable()
        {
            Move.Disable(); Look.Disable(); Jump.Disable(); Sprint.Disable(); Crouch.Disable();
            Interact.Disable(); Flashlight.Disable(); Pause.Disable(); DebugStats.Disable();
        }

        public void Dispose()
        {
            Move.Dispose(); Look.Dispose(); Jump.Dispose(); Sprint.Dispose(); Crouch.Dispose();
            Interact.Dispose(); Flashlight.Dispose(); Pause.Dispose(); DebugStats.Dispose();
        }
    }
}
