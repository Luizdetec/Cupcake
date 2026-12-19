using UnityEngine;
using UnityEngine.InputSystem;

namespace Mare
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial struct Controls
    {
        public static bool UsingPad { get; internal set; }
        public Vector2 move;
        public bool dodge, thrust, spin, jump, use, back;
        public bool next, previous, left, right, click;
        public Vector2 pointer, aim;
        public bool mouseAim;

        // On a gamepad B dodges in play. In menus and conversations it goes back, as Start does.
        public Controls InMenus
        {
            get
            {
                var c = this;
                c.back |= UsingPad && dodge;
                return c;
            }
        }
    }

    public sealed class GameInput
    {
        InputAction point, left, right, jump;
        Vector2 pointer;
        bool moved, clicked, dodged, jumped, aiming;

        public void Enable()
        {
            Controls.UsingPad = false;
            var actions = InputSystem.actions;
            point = actions.FindAction("UI/Point", true);
            left = actions.FindAction("UI/Click", true);
            right = actions.FindAction("UI/RightClick", true);
            jump = actions.FindAction("Player/Jump", true);
            point.performed += Point;
            left.performed += Click;
            right.performed += Dodge;
            jump.performed += Jump;
        }

        // Unity calls OnDisable without OnEnable when Awake throws.
        public void Disable()
        {
            if (point == null) return;
            point.performed -= Point;
            left.performed -= Click;
            right.performed -= Dodge;
            jump.performed -= Jump;
            moved = clicked = dodged = jumped = aiming = false;
        }

        void Point(InputAction.CallbackContext ctx)
        {
            var position = ctx.ReadValue<Vector2>();
            moved |= ctx.control.device is Mouse && position != pointer;
            pointer = position;
        }

        void Click(InputAction.CallbackContext ctx) => clicked |= ctx.control.device is Pointer && ctx.ReadValueAsButton();
        void Dodge(InputAction.CallbackContext ctx) => dodged |= ctx.ReadValueAsButton();
        // Player/Jump also binds the pad's confirm button. Cupcake jumps with RB.
        void Jump(InputAction.CallbackContext ctx) => jumped |= ctx.control.device is Keyboard;

        public Controls Read(bool gameplay)
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            var c = new Controls();
            if (pad != null)
            {
                c.move = pad.leftStick.ReadValue();
                c.previous = pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame;
                c.next = pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame;
                c.left = pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame;
                c.right = pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame;
                c.dodge = pad.buttonEast.wasPressedThisFrame;
                c.thrust = pad.buttonWest.wasPressedThisFrame;
                c.spin = pad.buttonNorth.wasPressedThisFrame;
                c.jump = pad.rightShoulder.wasPressedThisFrame;
                c.use = pad.buttonSouth.wasPressedThisFrame;
                c.back = pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame;
                if (c.move.sqrMagnitude > .04f || c.previous || c.next || c.left || c.right || c.dodge || c.thrust ||
                    c.spin || c.jump || c.use || c.back) Controls.UsingPad = true;
            }
            if (kb != null)
            {
                var keys = new Vector2();
                keys.x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) -
                           (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0);
                keys.y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) -
                           (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0);
                if (keys.sqrMagnitude >= c.move.sqrMagnitude) c.move = keys;
                c.previous |= kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
                c.next |= kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
                c.left |= kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame;
                c.right |= kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame;
                c.dodge |= kb.shiftKey.wasPressedThisFrame;
                c.thrust |= kb.jKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame;
                c.spin |= kb.kKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame;
                c.jump |= kb.fKey.wasPressedThisFrame;
                c.use |= kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
                c.back |= kb.escapeKey.wasPressedThisFrame;
            }
            if (pad == null || moved || clicked || dodged || jumped || kb?.anyKey.wasPressedThisFrame == true)
                Controls.UsingPad = false;
            aiming = gameplay && !Controls.UsingPad && (aiming || moved || clicked || dodged);
            c.pointer = pointer;
            c.mouseAim = aiming;
            c.click = clicked;
            c.dodge |= dodged;
            c.jump |= jumped;
            moved = clicked = dodged = jumped = false;
            c.move = Vector2.ClampMagnitude(c.move, 1);
            return c;
        }
    }

    // How hard the gamepad's two motors run, and for how long. Low is the heavy motor, High the light one.
    public readonly struct Pulse
    {
        public readonly float Low, High, Seconds;

        public Pulse(float low, float high, float seconds)
        {
            Low = low;
            High = high;
            Seconds = seconds;
        }
    }

    // The one owner of the gamepad's motors. It never runs on keyboard and mouse or with reduced motion, and stops whenever the game says the moment is over.
    public sealed class Rumble
    {
        readonly Settings settings;
        Pulse pulse;
        float left;
        public float Low { get; private set; }
        public float High { get; private set; }
        bool Allowed => Controls.UsingPad && !settings.ReduceMotion;

        public Rumble(Settings options) => settings = options;

        public void Play(Pulse next)
        {
            if (next.Seconds <= 0 || !Allowed) return;
            pulse = next;
            left = next.Seconds;
            Send(pulse.Low, pulse.High);
        }

        public void Tick(float dt, bool live)
        {
            left = live && Allowed ? left - dt : 0;
            if (left > 0) Send(pulse.Low, pulse.High);
            else Stop();
        }

        public void Stop()
        {
            left = 0;
            Send(0, 0);
        }

        void Send(float low, float high)
        {
            if (low == Low && high == High) return;
            Low = low;
            High = high;
            Gamepad.current?.SetMotorSpeeds(low, high);
        }
    }
}
