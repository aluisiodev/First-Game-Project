using UnityEngine;
using UnityEngine.InputSystem;

namespace AIBox
{
    /// <summary>
    /// First person controller (prototype).
    /// WASD walks, mouse looks, Shift runs, E uses the aimed object, Esc leaves the focus / frees the mouse.
    /// "Focus" = the camera goes to an object's view point (TV, notebook) and the player stops walking.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public Transform head;
        [Tooltip("Eye height in meters (1.45 ≈ a person 1.58 m tall).")]
        public float eyeHeight = 1.45f;
        public float speed = 1.8f;
        public float runMultiplier = 1.6f;
        [Tooltip("Degrees per pixel of mouse movement.")]
        public float sensitivity = 0.1f;
        public float aimRange = 2.2f;
        [Tooltip("Camera speed when going to/coming back from the focus.")]
        public float focusSpeed = 7f;
        [Tooltip("Locks the player during text screens and at the end of the game.")]
        public GameState state;

        CharacterController controller;
        float pitch;
        float verticalSpeed;
        Interactable target;
        GUIStyle labelStyle, actionStyle, helpStyle, hintStyle;
        int framesToIgnoreMouse;

        Interactable focused;
        Transform focusPoint;
        bool returningFromFocus;
        int focusStartFrame;
        bool wasLocked;

        /// <summary>True while the camera is on an object (or coming back from it). Other scripts use it to ignore keys.</summary>
        public bool InFocus => focused != null || returningFromFocus;
        public Interactable Focused => focused;
        /// <summary>Frame in which the focus started (so the same E does not enter and leave at once).</summary>
        public int FocusStartFrame => focusStartFrame;

        void Start()
        {
            controller = GetComponent<CharacterController>();
            if (head == null && Camera.main != null) head = Camera.main.transform;
            gameObject.layer = 2; // "Ignore Raycast", a built-in layer: the aim never hits the player's own body
            if (head != null) head.localPosition = new Vector3(0f, eyeHeight, 0f);
            CaptureCursor(true);
        }

        void CaptureCursor(bool capture)
        {
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
            // When locked, the cursor "jumps" to the center and the mouse reports a huge movement. Ignore those frames.
            if (capture) framesToIgnoreMouse = 3;
        }

        /// <summary>Takes the camera to the object's view point.</summary>
        public void Focus(Interactable who, Transform point, bool releaseMouse)
        {
            focused = who;
            focusPoint = point;
            returningFromFocus = false;
            focusStartFrame = Time.frameCount;
            target = null;
            if (releaseMouse) CaptureCursor(false);
        }

        /// <summary>Changes the view point without leaving the focus (e.g. moving closer to one of the desk screens).</summary>
        public void ChangeFocusPoint(Transform point)
        {
            if (focused != null && point != null) focusPoint = point;
        }

        /// <summary>Takes the player to a point (waking up in bed, etc.).</summary>
        public void Teleport(Transform point)
        {
            if (point == null) return;
            if (focused != null) LeaveFocus();
            returningFromFocus = false;
            if (controller == null) controller = GetComponent<CharacterController>();
            controller.enabled = false;
            transform.SetPositionAndRotation(point.position, Quaternion.Euler(0f, point.eulerAngles.y, 0f));
            controller.enabled = true;
            pitch = 0f;
            verticalSpeed = 0f;
            if (head != null)
            {
                head.localPosition = new Vector3(0f, eyeHeight, 0f);
                head.localEulerAngles = Vector3.zero;
            }
        }

        public void LeaveFocus()
        {
            if (focused == null) return;
            var who = focused;
            focused = null;
            focusPoint = null;
            returningFromFocus = true;
            CaptureCursor(true);
            who.OnFocusLost();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;

            bool locked = state != null && state.Locked;
            if (locked)
            {
                wasLocked = true;
                target = null;
                return;
            }
            if (wasLocked)
            {
                wasLocked = false;
                if (focused == null) CaptureCursor(true);
            }

            if (focused != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame && focused.CanLeaveFocus) LeaveFocus();
                return; // standing still while watching TV / using the notebook
            }
            if (returningFromFocus) return;

            bool wasCaptured = Cursor.lockState == CursorLockMode.Locked;
            if (keyboard.escapeKey.wasPressedThisFrame) CaptureCursor(false);
            if (mouse.leftButton.wasPressedThisFrame && !wasCaptured) CaptureCursor(true);

            if (framesToIgnoreMouse > 0)
            {
                framesToIgnoreMouse--;
            }
            else if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue() * sensitivity;
                transform.Rotate(0f, delta.x, 0f);
                pitch = Mathf.Clamp(pitch - delta.y, -85f, 85f);
                if (head != null) head.localEulerAngles = new Vector3(pitch, 0f, 0f);
            }

            Vector2 input = Vector2.zero;
            if (keyboard.wKey.isPressed) input.y += 1f;
            if (keyboard.sKey.isPressed) input.y -= 1f;
            if (keyboard.dKey.isPressed) input.x += 1f;
            if (keyboard.aKey.isPressed) input.x -= 1f;

            Vector3 direction = transform.forward * input.y + transform.right * input.x;
            if (direction.sqrMagnitude > 1f) direction.Normalize();
            float pace = keyboard.leftShiftKey.isPressed ? speed * runMultiplier : speed;

            if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -1f;
            verticalSpeed += Physics.gravity.y * Time.deltaTime;

            controller.Move((direction * pace + Vector3.up * verticalSpeed) * Time.deltaTime);

            // The player's own body is on the "Ignore Raycast" layer (Start): looking down, the ray could leave the capsule and hit it.
            target = null;
            if (head != null && Physics.Raycast(head.position, head.forward, out RaycastHit hit, aimRange,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                target = hit.collider.GetComponentInParent<Interactable>();
            }

            bool use = keyboard.eKey.wasPressedThisFrame || (wasCaptured && mouse.leftButton.wasPressedThisFrame);
            if (use && target != null && target.Action != null) target.Interact(this);
        }

        void LateUpdate()
        {
            if (head == null) return;
            float t = 1f - Mathf.Exp(-focusSpeed * Time.deltaTime);

            if (focused != null && focusPoint != null)
            {
                head.SetPositionAndRotation(
                    Vector3.Lerp(head.position, focusPoint.position, t),
                    Quaternion.Slerp(head.rotation, focusPoint.rotation, t));
            }
            else if (returningFromFocus)
            {
                Vector3 finalPos = transform.TransformPoint(new Vector3(0f, eyeHeight, 0f));
                Quaternion finalRot = transform.rotation * Quaternion.Euler(pitch, 0f, 0f);
                head.SetPositionAndRotation(
                    Vector3.Lerp(head.position, finalPos, t),
                    Quaternion.Slerp(head.rotation, finalRot, t));
                if ((head.position - finalPos).sqrMagnitude < 0.0001f && Quaternion.Angle(head.rotation, finalRot) < 0.5f)
                {
                    head.localPosition = new Vector3(0f, eyeHeight, 0f);
                    head.localEulerAngles = new Vector3(pitch, 0f, 0f);
                    returningFromFocus = false;
                }
            }
        }

        void OnGUI()
        {
            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label) { font = UIKit.TextFont(), alignment = TextAnchor.MiddleCenter, fontSize = 18 };
                labelStyle.normal.textColor = Color.white;
                actionStyle = new GUIStyle(labelStyle) { fontSize = 15 };
                actionStyle.normal.textColor = new Color(0.91f, 0.69f, 0.29f);
                helpStyle = new GUIStyle(GUI.skin.label) { font = UIKit.TextFont(), fontSize = 13 };
                helpStyle.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
                hintStyle = new GUIStyle(labelStyle) { fontSize = 14 };
                hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
            }

            // Scales the interface by the screen height (720 p = 1x), so the text has the same size at any resolution.
            float scale = Mathf.Max(0.5f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale, height = Screen.height / scale;
            float cx = width * 0.5f, cy = height * 0.5f;

            if (state != null && state.Locked) return;
            if (focused != null)
            {
                if (!string.IsNullOrEmpty(focused.FocusHint))
                    GUI.Label(new Rect(0f, height - 40f, width, 30f), focused.FocusHint, hintStyle);
                return;
            }
            if (returningFromFocus) return;

            GUI.color = new Color(1f, 1f, 1f, 0.8f);
            GUI.DrawTexture(new Rect(cx - 2f, cy - 2f, 4f, 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (target != null)
            {
                GUI.Label(new Rect(0f, cy + 20f, width, 26f), target.DisplayedName, labelStyle);
                if (target.Action != null)
                    GUI.Label(new Rect(0f, cy + 44f, width, 22f), "[E] " + target.Action, actionStyle);
            }

            GUI.Label(new Rect(12f, height - 26f, width - 24f, 22f),
                Loc.T("House/hint.controls"),
                helpStyle);
        }
    }
}
