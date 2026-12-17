using UnityEngine;
using UnityEngine.InputSystem;

namespace Mare
{
    public struct Controls
    {
        public static bool UsingPad => Gamepad.current != null &&
            Gamepad.current.lastUpdateTime > (Keyboard.current?.lastUpdateTime ?? 0);
        public Vector2 move;
        public bool dodge, thrust, spin, jump, use, back;
        public bool next, previous, click;
        public Vector2 pointer;
        public static Controls Read()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            var mouse = Mouse.current;
            var c = new Controls();
            if (kb != null)
            {
                c.move.x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) -
                           (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0);
                c.move.y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) -
                           (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0);
                c.previous = kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
                c.next = kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
                c.dodge = kb.spaceKey.wasPressedThisFrame || kb.shiftKey.wasPressedThisFrame;
                c.thrust = kb.jKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame;
                c.spin = kb.kKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame;
                c.jump = kb.fKey.wasPressedThisFrame;
                c.use = kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
                c.back = kb.escapeKey.wasPressedThisFrame;
            }
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > c.move.sqrMagnitude) c.move = stick;
                c.previous |= pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame;
                c.next |= pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame;
                c.dodge |= pad.buttonEast.wasPressedThisFrame;
                c.thrust |= pad.buttonWest.wasPressedThisFrame;
                c.spin |= pad.buttonNorth.wasPressedThisFrame;
                c.jump |= pad.rightShoulder.wasPressedThisFrame;
                c.use |= pad.buttonSouth.wasPressedThisFrame;
                c.back |= pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame;
            }
            if (mouse != null)
            {
                c.pointer = mouse.position.ReadValue();
                c.click = mouse.leftButton.wasPressedThisFrame;
                c.thrust |= c.click;
                c.spin |= mouse.rightButton.wasPressedThisFrame;
            }
            c.move = Vector2.ClampMagnitude(c.move, 1);
            return c;
        }
    }
}
