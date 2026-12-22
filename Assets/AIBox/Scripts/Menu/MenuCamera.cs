using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AIBox
{
    /// <summary>
    /// Menu camera: holds the main camera (the player's head) in a fixed cinematic shot,
    /// with a very subtle look that follows the mouse, and travels to the protagonist's eyes.
    /// Does not create a new camera: only writes the pose of the existing one, after the player controller.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class MenuCamera : MonoBehaviour
    {
        [Tooltip("The main camera (the player's head).")]
        public Transform head;
        [Tooltip("Empty object with the menu pose. Move it in the editor to adjust the framing.")]
        public Transform view;
        [Tooltip("Vertical field of view in the menu (degrees).")]
        public float fieldOfView = 60f;
        [Tooltip("How much the look turns following the mouse (degrees sideways, degrees up/down).")]
        public Vector2 maxLook = new Vector2(4f, 2.5f);
        [Tooltip("How fast the look catches up with the mouse (lower = lazier).")]
        public float smoothness = 2.5f;
        [Tooltip("Breathing: vertical offset in meters.")]
        public float breathing = 0.004f;

        public bool Active { get; private set; }
        public bool IsTraveling { get; private set; }

        Camera cam;
        float gameFieldOfView;
        Vector2 look;
        Vector3 originPos, destinationPos;
        Quaternion originRot, destinationRot;
        float originFov, destinationFov;
        float travelStart, travelDuration;
        Action onArrive;
        Transform viewFrom;
        float switchStart, switchDuration, fromField, toField;

        /// <summary>Puts the camera in the menu shot.</summary>
        public void Show()
        {
            if (head == null || view == null) return;
            cam = head.GetComponent<Camera>();
            if (cam != null)
            {
                gameFieldOfView = cam.fieldOfView;
                cam.fieldOfView = fieldOfView;
            }
            look = LookTarget();
            Active = true;
            IsTraveling = false;
            ApplyMenuPose();
        }

        /// <summary>
        /// Slides from the current shot to another menu shot (from the door to the CRT, for example), without stopping the mouse look.
        /// </summary>
        public void ChangeView(Transform newValue, float duration, float newField)
        {
            if (!Active || newValue == null) { if (newValue != null) view = newValue; return; }
            viewFrom = view;
            view = newValue;
            fromField = cam != null ? cam.fieldOfView : fieldOfView;
            toField = newField;
            switchStart = Time.time;
            switchDuration = Mathf.Max(0.05f, duration);
        }

        /// <summary>Travels from the menu shot to the given pose (in world coordinates) and tells when it arrives.</summary>
        public void GoTo(Vector3 position, Quaternion rotation, float duration, Action arrived)
        {
            if (!Active || head == null) { arrived?.Invoke(); return; }
            originPos = head.position;
            originRot = head.rotation;
            originFov = cam != null ? cam.fieldOfView : fieldOfView;
            destinationPos = position;
            destinationRot = rotation;
            destinationFov = gameFieldOfView > 1f ? gameFieldOfView : originFov;
            travelStart = Time.time;
            travelDuration = Mathf.Max(0.05f, duration);
            onArrive = arrived;
            IsTraveling = true;
        }

        /// <summary>Releases the camera at once (no travel) and gives back the game's field of view.</summary>
        public void Release()
        {
            if (!Active) return;
            Active = false;
            IsTraveling = false;
            onArrive = null;
            if (cam != null && gameFieldOfView > 1f) cam.fieldOfView = gameFieldOfView;
        }

        void LateUpdate()
        {
            if (!Active || head == null) return;

            if (IsTraveling)
            {
                float t = Mathf.Clamp01((Time.time - travelStart) / travelDuration);
                float s = t * t * (3f - 2f * t); // ease in-out
                head.SetPositionAndRotation(Vector3.Lerp(originPos, destinationPos, s), Quaternion.Slerp(originRot, destinationRot, s));
                if (cam != null) cam.fieldOfView = Mathf.Lerp(originFov, destinationFov, s);
                if (t >= 1f)
                {
                    var action = onArrive;
                    Release();
                    action?.Invoke();
                }
                return;
            }

            float k = 1f - Mathf.Exp(-smoothness * Time.unscaledDeltaTime);
            look = Vector2.Lerp(look, LookTarget(), k);
            ApplyMenuPose();
        }

        void ApplyMenuPose()
        {
            Vector3 basePos = view.position;
            Quaternion baseRot = view.rotation;
            if (viewFrom != null)
            {
                float t = Mathf.Clamp01((Time.time - switchStart) / switchDuration);
                float s = t * t * (3f - 2f * t);
                basePos = Vector3.Lerp(viewFrom.position, view.position, s);
                baseRot = Quaternion.Slerp(viewFrom.rotation, view.rotation, s);
                if (cam != null) cam.fieldOfView = Mathf.Lerp(fromField, toField, s);
                if (t >= 1f) viewFrom = null;
            }
            Quaternion rot = baseRot * Quaternion.Euler(-look.y, look.x, 0f);
            Vector3 pos = basePos + Vector3.up * (Mathf.Sin(Time.time * 1.3f) * breathing);
            head.SetPositionAndRotation(pos, rot);
        }

        /// <summary>Mouse position on the screen (-1 to 1) turned into look degrees.</summary>
        Vector2 LookTarget()
        {
            var mouse = Mouse.current;
            if (mouse == null || Screen.width <= 0 || Screen.height <= 0) return Vector2.zero;
            Vector2 p = mouse.position.ReadValue();
            float x = Mathf.Clamp(p.x / Screen.width * 2f - 1f, -1f, 1f);
            float y = Mathf.Clamp(p.y / Screen.height * 2f - 1f, -1f, 1f);
            return new Vector2(x * maxLook.x, y * maxLook.y);
        }
    }
}
