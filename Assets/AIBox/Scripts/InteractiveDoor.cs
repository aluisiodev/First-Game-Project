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
        Collider[] colliders;
        CharacterController walker;
        bool letsPass;

        public override string Action => open ? Loc.T("House/action.close_door") : Loc.T("House/action.open_door");

        void Start()
        {
            colliders = (hinge != null ? hinge : transform).GetComponentsInChildren<Collider>();
            angle = open ? openAngle : 0f;
            Apply();
        }

        public override void Interact(FirstPersonController player)
        {
            open = !open;
            if (player != null) walker = player.GetComponent<CharacterController>();
            LetPass(true);
        }

        void Update()
        {
            float target = open ? openAngle : 0f;
            if (Mathf.Approximately(angle, target))
            {
                // Only becomes solid again when nobody is inside the leaf.
                if (letsPass && !Touching()) LetPass(false);
                return;
            }
            angle = Mathf.MoveTowards(angle, target, degreesPerSecond * Time.deltaTime);
            Apply();
        }

        /// <summary>
        /// While it swings (and until the player leaves the leaf) the door does not block: a moving solid door pushes the player
        /// to the other side. Triggers are still seen by the aim, so E keeps working.
        /// </summary>
        void LetPass(bool pass)
        {
            letsPass = pass;
            if (colliders == null) return;
            foreach (var c in colliders) if (c != null) c.isTrigger = pass;
        }

        bool Touching()
        {
            if (walker == null || colliders == null) return false;
            foreach (var c in colliders)
                if (c != null && Physics.ComputePenetration(c, c.transform.position, c.transform.rotation,
                        walker, walker.transform.position, walker.transform.rotation, out _, out _)) return true;
            return false;
        }

        void Apply()
        {
            if (hinge != null) hinge.localEulerAngles = new Vector3(0f, angle, 0f);
        }
    }
}
