// Spiral Nightmares - player motor (Phase 1 vertical slice).
// CharacterController based movement driving the Mixamo Humanoid animator.
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpiralNightmares
{
    public enum SNRole { Archer, Tinkerer }
    public enum SNGrip { None, Push, Pull }

    [RequireComponent(typeof(CharacterController))]
    public class SNPlayerMotor : MonoBehaviour
    {
        public SNRole role = SNRole.Archer;
        [Tooltip("0 = player 1 keys (WASD), 1 = player 2 keys (arrows), -1 = driven by AI/network")]
        public int localPlayerIndex = 0;
        public bool inputEnabled = true;

        public float walkSpeed = 1.6f;
        public float runSpeed = 3.8f;
        public float crouchSpeed = 0.9f;
        public float carrySpeed = 1.1f;
        public float jumpHeight = 1.0f;
        public float gravity = -18f;
        public float glideFallSpeed = -1.6f;
        public float turnSpeed = 12f;
        [Tooltip("Max turn rate in degrees per second (smooth small-radius turns).")]
        public float maxTurnRate = 420f;
        public float pushGrindSpeed = 0.45f;
        public float pullStepSpeed = 0.5f;
        public float slopeLeanMax = 14f;
        [Tooltip("Stick magnitude above which the child runs.")]
        public float runStickThreshold = 0.85f;

        [HideInInspector] public Vector2 moveInput;
        [HideInInspector] public bool runInput, crouchInput, jumpPressed, interactPressed, interactHeld, aimHeld, actionPressed, throwPressed, glideHeld;
        [HideInInspector] public Vector3 externalMove; // used by AI / tests
        [HideInInspector] public bool useExternalInput;

        public bool IsCrouching { get; private set; }
        public bool IsCarrying { get; set; }
        public bool IsAiming { get; private set; }
        public bool IsGliding { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsGrounded => cc != null && cc.isGrounded;
        public float PlanarSpeed { get; private set; }
        public Vector3 Velocity => cc != null ? cc.velocity : velocity;
        /// <summary>Intended planar move direction this frame (camera-relative input), magnitude 0..1.</summary>
        public Vector3 DesiredPlanarDir { get; private set; }
        public SNGrip Grip => grip;
        public Gamepad AssignedGamepad { get; private set; }
        public Vector2 LastMoveInput => moveInput;

        SNGrip grip = SNGrip.None;
        Vector3 gripFacing;
        Transform visual;
        Quaternion visualBaseRot;
        float leanPitch, leanRoll;

        CharacterController cc;
        Animator anim;
        Vector3 velocity;
        float standingHeight, standingCenterY;
        bool hasAnim;

        static readonly int P_Speed = Animator.StringToHash("Speed");
        static readonly int P_Crouch = Animator.StringToHash("Crouch");
        static readonly int P_Carry = Animator.StringToHash("Carry");
        static readonly int P_Aim = Animator.StringToHash("Aim");
        static readonly int P_Grounded = Animator.StringToHash("Grounded");
        static readonly int P_VSpeed = Animator.StringToHash("VSpeed");
        static readonly int P_Glide = Animator.StringToHash("Glide");

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            anim = GetComponentInChildren<Animator>();
            hasAnim = anim != null && anim.runtimeAnimatorController != null;
            standingHeight = cc.height;
            standingCenterY = cc.center.y;
            if (anim != null) { visual = anim.transform; visualBaseRot = visual.localRotation; }
        }

        /// <summary>Called by the interactor while holding a pushable/pullable. facing = direction toward the object.</summary>
        public void SetGrip(SNGrip g, Vector3 facing)
        {
            grip = g;
            facing.y = 0;
            if (facing.sqrMagnitude > 0.0001f) gripFacing = facing.normalized;
        }

        public void SetAnimator(Animator a) { anim = a; hasAnim = anim != null && anim.runtimeAnimatorController != null; }

        void Update()
        {
            ReadInput();
            Tick(Time.deltaTime);
        }

        void ReadInput()
        {
            // External drive (AI companion, network, automated tests): keep flags set from outside, consume one-shot presses.
            if (!useExternalInput) { jumpPressed = false; actionPressed = false; throwPressed = false; interactPressed = false; }
            if (useExternalInput || !inputEnabled || localPlayerIndex < 0) { if (!useExternalInput) { moveInput = Vector2.zero; runInput = false; } return; }
            float x = 0, y = 0;
            bool interactDown = false;
            bool jumpDown = false, jumpHeld = false, crouch = false, interact = false, aim = false, action = false, throwB = false, run = false;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (localPlayerIndex == 0)
                {
                    if (kb.aKey.isPressed) x -= 1; if (kb.dKey.isPressed) x += 1;
                    if (kb.sKey.isPressed) y -= 1; if (kb.wKey.isPressed) y += 1;
                    run = kb.leftShiftKey.isPressed;
                    crouch = kb.leftCtrlKey.isPressed;
                    jumpDown = kb.spaceKey.wasPressedThisFrame;
                    interact = kb.eKey.isPressed;
                    interactDown = kb.eKey.wasPressedThisFrame;
                    aim = kb.fKey.isPressed;
                    action = kb.qKey.wasPressedThisFrame;
                    throwB = kb.rKey.wasPressedThisFrame;
                    jumpHeld = kb.spaceKey.isPressed;
                }
                else
                {
                    if (kb.leftArrowKey.isPressed) x -= 1; if (kb.rightArrowKey.isPressed) x += 1;
                    if (kb.downArrowKey.isPressed) y -= 1; if (kb.upArrowKey.isPressed) y += 1;
                    run = kb.rightShiftKey.isPressed;
                    crouch = kb.rightCtrlKey.isPressed;
                    jumpDown = kb.enterKey.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame;
                    interact = kb.numpad1Key.isPressed;
                    interactDown = kb.numpad1Key.wasPressedThisFrame;
                    aim = kb.numpad2Key.isPressed;
                    action = kb.numpad3Key.wasPressedThisFrame;
                    throwB = kb.numpad4Key.wasPressedThisFrame;
                    jumpHeld = kb.enterKey.isPressed || kb.numpad0Key.isPressed;
                }
            }
            // Gamepad: pad 0 -> player 0, pad 1 -> player 1. With a single pad, it controls player 0 only.
            var pads = Gamepad.all;
            Gamepad pad = (localPlayerIndex >= 0 && localPlayerIndex < pads.Count) ? pads[localPlayerIndex] : null;
            AssignedGamepad = pad;
            float stickMag = 0f;
            if (pad != null)
            {
                Vector2 st = pad.leftStick.ReadValue();
                Vector2 dp = pad.dpad.ReadValue();
                Vector2 mv = dp.sqrMagnitude > 0.01f ? dp : st;
                stickMag = Mathf.Clamp01(mv.magnitude);
                if (mv.sqrMagnitude > 0.02f) { x += mv.x; y += mv.y; }
                run |= pad.leftShoulder.isPressed || pad.leftTrigger.ReadValue() > 0.5f || (dp.sqrMagnitude <= 0.01f && stickMag >= runStickThreshold);
                crouch |= pad.buttonEast.isPressed;          // B / Circle
                jumpDown |= pad.buttonSouth.wasPressedThisFrame; // A / Cross
                jumpHeld |= pad.buttonSouth.isPressed;
                interact |= pad.buttonWest.isPressed;
                interactDown |= pad.buttonWest.wasPressedThisFrame;        // X / Square: interact, push, pull
                aim |= pad.rightTrigger.ReadValue() > 0.5f;
                action |= pad.rightShoulder.wasPressedThisFrame; // bow / tool
                throwB |= pad.buttonNorth.wasPressedThisFrame;   // Y / Triangle
            }
            runInput = run; crouchInput = crouch; jumpPressed = jumpDown; interactHeld = interact;
            interactPressed = interactDown;
            aimHeld = aim; actionPressed = action; throwPressed = throwB; glideHeld = jumpHeld;
            moveInput = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            // analog partial tilt = walk pace; keep magnitude so speed scales
            if (pad != null && stickMag > 0f && stickMag < 0.2f) moveInput = Vector2.zero;
        }

        /// <summary>Advance the motor by dt. Public so automated Play Mode tests can drive it deterministically.</summary>
        public void Tick(float dt)
        {
            if (IsDead) { ApplyGravityOnly(dt); UpdateAnimator(); return; }

            Vector3 wish = useExternalInput ? externalMove : new Vector3(moveInput.x, 0, moveInput.y);
            // camera-relative if a camera exists and input is player driven
            if (!useExternalInput && Camera.main != null)
            {
                var f = Camera.main.transform.forward; f.y = 0; f.Normalize();
                var r = Camera.main.transform.right; r.y = 0; r.Normalize();
                wish = f * moveInput.y + r * moveInput.x;
            }
            wish = Vector3.ClampMagnitude(wish, 1f);
            DesiredPlanarDir = wish;

            IsCrouching = crouchInput && cc.isGrounded && !IsCarrying;
            IsAiming = aimHeld && role == SNRole.Archer && !IsCarrying;
            float target = IsCarrying ? carrySpeed : IsCrouching ? crouchSpeed : (runInput && !IsAiming ? runSpeed : walkSpeed);
            if (IsAiming) target = crouchSpeed;
            Vector3 planar;
            float maxTurn = maxTurnRate * dt;

            if (grip == SNGrip.Push || grip == SNGrip.Pull)
            {
                // Holding an object: always face it. Push = slow grind forward into it. Pull = step backward while facing it.
                if (gripFacing.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(gripFacing, Vector3.up), maxTurn * 1.5f);
                float along = Vector3.Dot(wish, gripFacing); // + = toward the object
                float speed = grip == SNGrip.Push ? pushGrindSpeed : pullStepSpeed;
                float drive = grip == SNGrip.Push ? Mathf.Max(0f, along) : Mathf.Min(0f, along);
                planar = gripFacing * drive * speed;
                runInput = false;
            }
            else
            {
                // Always face the movement direction: no backward walking, no strafing.
                // The child turns (smoothly, small radius) toward the input and moves along its own facing.
                float mag = wish.magnitude;
                if (mag > 0.001f)
                {
                    var look = Quaternion.LookRotation(wish.normalized, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, look, maxTurn);
                }
                float align = mag > 0.001f ? Mathf.Clamp01(Vector3.Dot(transform.forward, wish.normalized)) : 0f;
                planar = transform.forward * (mag * target * align);
            }

            if (cc.isGrounded)
            {
                if (velocity.y < 0) velocity.y = -2f;
                if (jumpPressed && !IsCrouching && !IsCarrying)
                {
                    velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    Trigger("Jump");
                }
            }
            velocity.y += gravity * dt;
            IsGliding = glideHeld && !cc.isGrounded && velocity.y < 0f && !IsCarrying;
            if (IsGliding && velocity.y < glideFallSpeed) velocity.y = glideFallSpeed;

            bool wasGrounded = cc.isGrounded;
            cc.Move((planar + Vector3.up * velocity.y) * dt);
            if (!wasGrounded && cc.isGrounded && velocity.y < -6f) Trigger("Land");

            var v = cc.velocity; v.y = 0;
            PlanarSpeed = v.magnitude;
            UpdatePosture(dt);

            // crouch capsule shrink (collision only)
            float h = IsCrouching ? standingHeight * 0.6f : standingHeight;
            cc.height = h;
            cc.center = new Vector3(cc.center.x, IsCrouching ? standingCenterY - (standingHeight - h) * 0.5f : standingCenterY, cc.center.z);

            if (useExternalInput) { jumpPressed = false; actionPressed = false; } // throwPressed is consumed by SNInteractor
            if (actionPressed) Trigger(role == SNRole.Archer ? "Shoot" : "Swing");
            if (throwPressed && IsCarrying) { Trigger("Throw"); }
            UpdateAnimator();
        }

        // Posture: lean into slopes, lean forward while running.
        void UpdatePosture(float dt)
        {
            if (visual == null || visual == transform) return;
            float targetPitch = 0f, targetRoll = 0f;
            if (cc.isGrounded && Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                Vector3 n = hit.normal;
                float fwd = Vector3.Dot(Vector3.ProjectOnPlane(n, transform.right).normalized, transform.up);
                float side = Vector3.Dot(Vector3.ProjectOnPlane(n, transform.forward).normalized, transform.up);
                targetPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(Vector3.Dot(n, transform.forward), -1f, 1f)) * Mathf.Rad2Deg, -slopeLeanMax, slopeLeanMax);
                targetRoll = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(Vector3.Dot(n, transform.right), -1f, 1f)) * Mathf.Rad2Deg, -slopeLeanMax, slopeLeanMax);
            }
            if (PlanarSpeed > walkSpeed * 1.3f && grip == SNGrip.None) targetPitch += 10f * Mathf.Clamp01((PlanarSpeed - walkSpeed) / (runSpeed - walkSpeed)); // run leaning forward
            if (grip == SNGrip.Push) targetPitch += 12f;
            if (grip == SNGrip.Pull) targetPitch -= 10f;
            float k = 1f - Mathf.Exp(-8f * dt);
            leanPitch = Mathf.Lerp(leanPitch, targetPitch, k);
            leanRoll = Mathf.Lerp(leanRoll, targetRoll, k);
            visual.localRotation = visualBaseRot * Quaternion.Euler(leanPitch, 0f, leanRoll);
        }

        void ApplyGravityOnly(float dt)
        {
            velocity.y += gravity * dt;
            if (cc.isGrounded && velocity.y < 0) velocity.y = -2f;
            cc.Move(Vector3.up * velocity.y * dt);
        }

        public void Trigger(string name)
        {
            if (hasAnim) anim.SetTrigger(name);
        }

        public void Die()
        {
            if (IsDead) return;
            IsDead = true;
            Trigger("Die");
        }

        void UpdateAnimator()
        {
            if (!hasAnim) return;
            float norm = Mathf.Clamp01(PlanarSpeed / runSpeed);
            anim.SetFloat(P_Speed, norm, 0.1f, Time.deltaTime > 0 ? Time.deltaTime : 0.02f);
            anim.SetBool(P_Crouch, IsCrouching);
            anim.SetBool(P_Carry, IsCarrying);
            anim.SetBool(P_Aim, IsAiming);
            anim.SetBool(P_Grounded, cc.isGrounded);
            anim.SetBool(P_Glide, IsGliding);
            anim.SetFloat(P_VSpeed, velocity.y);
        }

        public string CurrentClipName()
        {
            if (anim == null || anim.runtimeAnimatorController == null) return "(no animator)";
            var ci = anim.GetCurrentAnimatorClipInfo(0);
            if (ci.Length == 0) return "(none)";
            var best = ci[0];
            foreach (var c in ci) if (c.weight > best.weight) best = c;
            return best.clip != null ? best.clip.name : "(none)";
        }
    }
}
