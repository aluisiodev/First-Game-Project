using UnityEngine;

namespace AIBox
{
    /// <summary>Door with a hinge: E opens and closes it.</summary>
    public class InteractiveDoor : Interactable
    {
        [Tooltip("Rotated object (pivot at the hinge). The door leaf is its child.")]
        public Transform hinge;
        public float openAngle = -100f;
        public bool open = true;
        public float degreesPerSecond = 240f;
        float angle;

        public override string Action => open ? Loc.T("House/action.close_door") : Loc.T("House/action.open_door");

        void Start()
        {
            angle = open ? openAngle : 0f;
            Apply();
        }

        public override void Interact(FirstPersonController player) => open = !open;

        void Update()
        {
            float target = open ? openAngle : 0f;
            if (Mathf.Approximately(angle, target)) return;
            angle = Mathf.MoveTowards(angle, target, degreesPerSecond * Time.deltaTime);
            Apply();
        }

        void Apply()
        {
            if (hinge != null) hinge.localEulerAngles = new Vector3(0f, angle, 0f);
        }
    }
}
