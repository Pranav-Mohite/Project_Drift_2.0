using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using UnityEngine.PlayerLoop;

/// <summary>
/// Full gamepad mapping using Unity's New Input System.
/// Every button, stick, trigger, D-pad, and shoulder is exposed as:
///   - A public state field  (read by any script this frame)
///   - A UnityEvent          (wire up listeners in Inspector or via code)
///
/// Setup:
///   1. Create a PlayerInputActions asset with Action Map "Player" —
///      see the ACTION MAP REFERENCE comment block at the bottom of this file.
///   2. Tick "Generate C# Class" in the asset Inspector → Apply.
///   3. Add a PlayerInput component to this GameObject.
///      Assign the asset. Set Behavior to "Send Messages".
/// </summary>
public class Controller_Mapping_NIS : MonoBehaviour
{
    // =========================================================
    // VISUAL REFERENCES  (optional — same as original script)
    // =========================================================
    [Header("Visuals (optional)")]
    public Transform joystickObj;
    public Transform buttonObj;
    public Transform ltObj;
    public Transform rtObj;
    public float maxAngle = 30f;

    private Material joystickMat, buttonMat, ltMat, rtMat;

    // =========================================================
    // PUBLIC INPUT STATE
    // Read these from any other script (CarController, UIManager…)
    // =========================================================

    [Header("── Sticks ──")]
    public Vector2 leftStick;          // full 2D value
    public Vector2 rightStick;
    public float steerValue;         // leftStick.X  alias for car steering
    public bool leftStickPressed;   // L3
    public bool rightStickPressed;  // R3

    [Header("── Triggers ──")]
    public float leftTrigger;        // 0 → 1
    public float rightTrigger;       // 0 → 1
    public float throttleValue;      // rightTrigger - leftTrigger  (-1 → 1)
    public float throttleRaw;        // Mathf.Round(rightTrigger)   (0 or 1)

    [Header("── Face Buttons ──")]
    public bool buttonSouth;           // A / Cross
    public bool buttonEast;            // B / Circle
    public bool buttonWest;            // X / Square
    public bool buttonNorth;           // Y / Triangle

    [Header("── Shoulders ──")]
    public bool leftShoulder;          // LB / L1
    public bool rightShoulder;         // RB / R1

    [Header("── Menu ──")]
    public bool startButton;           // Start / Options
    public bool selectButton;          // Back / Share / Select

    [Header("── D-Pad ──")]
    public Vector2 dpad;               // full 2D value  (each axis -1, 0, 1)
    public bool dpadUp;
    public bool dpadDown;
    public bool dpadLeft;
    public bool dpadRight;

    [Header("── Convenience Aliases ──")]
    // Rename these freely; they just point to the buttons above
    public bool _gamePadConnected;
    public bool handBrake => buttonSouth;
    public bool respawn => buttonNorth;
    public bool pause => startButton;

    // =========================================================
    // UNITY EVENTS  — wire in Inspector or subscribe in code
    // =========================================================
    [Header("── Events : Face Buttons ──")]
    public UnityEvent onButtonSouthPressed;
    public UnityEvent onButtonSouthReleased;
    public UnityEvent onButtonEastPressed;
    public UnityEvent onButtonEastReleased;
    public UnityEvent onButtonWestPressed;
    public UnityEvent onButtonWestReleased;
    public UnityEvent onButtonNorthPressed;
    public UnityEvent onButtonNorthReleased;

    [Header("── Events : Shoulders ──")]
    public UnityEvent onLeftShoulderPressed;
    public UnityEvent onLeftShoulderReleased;
    public UnityEvent onRightShoulderPressed;
    public UnityEvent onRightShoulderReleased;

    [Header("── Events : Stick Clicks ──")]
    public UnityEvent onLeftStickPressed;
    public UnityEvent onLeftStickReleased;
    public UnityEvent onRightStickPressed;
    public UnityEvent onRightStickReleased;

    [Header("── Events : D-Pad ──")]
    public UnityEvent onDpadUp;
    public UnityEvent onDpadDown;
    public UnityEvent onDpadLeft;
    public UnityEvent onDpadRight;

    [Header("── Events : Menu ──")]
    public UnityEvent onStartPressed;
    public UnityEvent onSelectPressed;

    // =========================================================
    // DEVICE STATE
    // =========================================================

    // =========================================================
    // LIFECYCLE
    // =========================================================

    public static Controller_Mapping_NIS Instance { get; private set; }

    void Awake()
    {
        Instance = this;

        RefreshGamepadState();
    }

    void Start()
    {
        InputSystem.onDeviceChange += OnDeviceChange;
        CacheMaterials();
    }

    void OnDestroy()
    {
        InputSystem.onDeviceChange -= OnDeviceChange;
    }

    private void RefreshGamepadState()
    {
        // Gamepad.all includes wired, wireless, and dongle-connected pads
        _gamePadConnected = Gamepad.all.Count > 0;
    }

    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (device is not Gamepad) return;

        switch (change)
        {
            case InputDeviceChange.Added:
            case InputDeviceChange.Reconnected:
            case InputDeviceChange.Enabled:        // catches some dongle wakeup cases
                _gamePadConnected = true;
                break;

            case InputDeviceChange.Removed:
            case InputDeviceChange.Disconnected:
            case InputDeviceChange.Disabled:
                // Re-check all rather than blindly setting false,
                // in case multiple gamepads are connected
                RefreshGamepadState();
                break;
        }
    }

    // =========================================================
    // NEW INPUT SYSTEM CALLBACKS  (Send Messages)
    // PlayerInput calls On<ActionName> automatically.
    // =========================================================

    // ── Sticks ──────────────────────────────────────────────

    private void OnMove(InputValue v)
    {
        leftStick = v.Get<Vector2>();
        steerValue = leftStick.x;
    }

    private void OnLook(InputValue v)
    {
        rightStick = v.Get<Vector2>();
    }

    private void OnLeftStickClick(InputValue v)
    {
        leftStickPressed = v.isPressed;
        if (v.isPressed) onLeftStickPressed?.Invoke();
        else onLeftStickReleased?.Invoke();
    }

    private void OnRightStickClick(InputValue v)
    {
        rightStickPressed = v.isPressed;
        if (v.isPressed) onRightStickPressed?.Invoke();
        else onRightStickReleased?.Invoke();
    }

    // ── Triggers ─────────────────────────────────────────────

    private void OnRightTrigger(InputValue v)
    {
        rightTrigger = v.Get<float>();
        RefreshThrottle();
    }

    private void OnLeftTrigger(InputValue v)
    {
        leftTrigger = v.Get<float>();
        RefreshThrottle();
    }

    private void RefreshThrottle()
    {
        throttleValue = rightTrigger - leftTrigger;
        throttleRaw = Mathf.Round(rightTrigger);
    }

    // ── Face Buttons ─────────────────────────────────────────

    private void OnButtonSouth(InputValue v)
    {
        buttonSouth = v.isPressed;
        if (v.isPressed) onButtonSouthPressed?.Invoke();
        else onButtonSouthReleased?.Invoke();
    }

    private void OnButtonEast(InputValue v)
    {
        buttonEast = v.isPressed;
        if (v.isPressed) onButtonEastPressed?.Invoke();
        else onButtonEastReleased?.Invoke();
    }

    private void OnButtonWest(InputValue v)
    {
        buttonWest = v.isPressed;
        if (v.isPressed) onButtonWestPressed?.Invoke();
        else onButtonWestReleased?.Invoke();
    }

    private void OnButtonNorth(InputValue v)
    {
        buttonNorth = v.isPressed;
        if (v.isPressed) onButtonNorthPressed?.Invoke();
        else onButtonNorthReleased?.Invoke();
    }

    // ── Shoulders ────────────────────────────────────────────

    private void OnLeftShoulder(InputValue v)
    {
        leftShoulder = v.isPressed;
        if (v.isPressed) onLeftShoulderPressed?.Invoke();
        else onLeftShoulderReleased?.Invoke();
    }

    private void OnRightShoulder(InputValue v)
    {
        rightShoulder = v.isPressed;
        if (v.isPressed) onRightShoulderPressed?.Invoke();
        else onRightShoulderReleased?.Invoke();
    }

    // ── Menu Buttons ─────────────────────────────────────────

    private void OnStart(InputValue v)
    {
        startButton = v.isPressed;
        if (v.isPressed) onStartPressed?.Invoke();
    }

    private void OnSelect(InputValue v)
    {
        selectButton = v.isPressed;
        if (v.isPressed) onSelectPressed?.Invoke();
    }

    // ── D-Pad ────────────────────────────────────────────────

    private void OnDpad(InputValue v)
    {
        dpad = v.Get<Vector2>();

        bool newUp = dpad.y > 0.5f;
        bool newDown = dpad.y < -0.5f;
        bool newLeft = dpad.x < -0.5f;
        bool newRight = dpad.x > 0.5f;

        // Fire events only on the frame a direction is first pressed
        if (newUp && !dpadUp) onDpadUp?.Invoke();
        if (newDown && !dpadDown) onDpadDown?.Invoke();
        if (newLeft && !dpadLeft) onDpadLeft?.Invoke();
        if (newRight && !dpadRight) onDpadRight?.Invoke();

        dpadUp = newUp;
        dpadDown = newDown;
        dpadLeft = newLeft;
        dpadRight = newRight;
    }

    // =========================================================
    // VISUALS  (identical logic to original, kept optional)
    // =========================================================
    void Update()
    {
        if (!_gamePadConnected) return;
        if (joystickObj == null || buttonObj == null || ltObj == null || rtObj == null) return;
        UpdateVisuals();
    }

    private void CacheMaterials()
    {
        if (joystickObj != null) joystickMat = joystickObj.GetComponentInChildren<MeshRenderer>().material;
        if (buttonObj != null) buttonMat = buttonObj.GetComponent<MeshRenderer>().material;
        if (ltObj != null) ltMat = ltObj.GetComponent<MeshRenderer>().material;
        if (rtObj != null) rtMat = rtObj.GetComponent<MeshRenderer>().material;
    }

    private void UpdateVisuals()
    {
        // Joystick tilt
        joystickMat.color = leftStick.magnitude > 0 ? Color.yellow : Color.black;
        joystickObj.localRotation = Quaternion.Euler(0, 0, leftStick.x * maxAngle);

        // Face button glow (uses buttonSouth like original)
        buttonMat.color = buttonSouth ? Color.yellow : Color.black;

        // Trigger tilt
        float tiltLt = -leftTrigger * 12f;
        float tiltRt = rightTrigger * 12f;
        ltObj.localRotation = Quaternion.Euler(-90f, tiltLt, 0f);
        rtObj.localRotation = Quaternion.Euler(-90f, tiltRt, 0f);
        ltMat.color = leftTrigger > 0 ? Color.yellow : Color.black;
        rtMat.color = rightTrigger > 0 ? Color.yellow : Color.black;
    }
}

/*
=============================================================
  ACTION MAP REFERENCE  —  PlayerInputActions asset setup
=============================================================

Action Map : Player

  ACTION NAME        TYPE          BINDING
  ─────────────────────────────────────────────────
  Move               Value/Vec2    Left Stick
  Look               Value/Vec2    Right Stick
  LeftStickClick     Button        Left Stick Press  (L3)
  RightStickClick    Button        Right Stick Press (R3)

  LeftTrigger        Value/Float   Left Trigger
  RightTrigger       Value/Float   Right Trigger

  ButtonSouth        Button        Button South  (A / Cross)
  ButtonEast         Button        Button East   (B / Circle)
  ButtonWest         Button        Button West   (X / Square)
  ButtonNorth        Button        Button North  (Y / Triangle)

  LeftShoulder       Button        Left Shoulder  (LB / L1)
  RightShoulder      Button        Right Shoulder (RB / R1)

  Start              Button        Start / Options
  Select             Button        Select / Share / Back

  Dpad               Value/Vec2    D-Pad

=============================================================
  READING FROM ANOTHER SCRIPT
=============================================================

  // Get the reference once
  Controller_Mapping_NIS input;
  void Start() => input = FindObjectOfType<Controller_Mapping_NIS>();

  // Read state fields directly
  void Update()
  {
      float steer    = input.steerValue;
      float throttle = input.throttleValue;
      bool  drift    = input.handBrake;    // alias → buttonSouth
      bool  boost    = input.nitro;        // alias → buttonWest
      if (input.dpadUp) ChangeCamera();
  }

  // OR subscribe to an event in code
  void Start()
  {
      input.onStartPressed.AddListener(OpenPauseMenu);
      input.onButtonNorthPressed.AddListener(OpenMap);
  }
=============================================================
*/