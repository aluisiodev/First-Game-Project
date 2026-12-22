using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Something in the building outside the apartment (elevator, stairs, neighbor's door...): only gives a thought.
    /// One text per day (the last one repeats); optional paranoia.
    /// </summary>
    public class BuildingObject : Interactable
    {
        public GameState state;
        [Tooltip("Key of the action text, in the House table.")]
        public string action = "House/action.look";
        [Tooltip("Keys of the thoughts, one per day.")]
        public string[] thoughtsByDay;
        public float paranoia;

        public override string Action => Loc.T(action);

        public override void Interact(FirstPersonController player)
        {
            if (state == null) state = FindAnyObjectByType<GameState>();
            if (state == null || thoughtsByDay == null || thoughtsByDay.Length == 0) return;
            int i = Mathf.Clamp(state.day - 1, 0, thoughtsByDay.Length - 1);
            if (paranoia > 0f) state.AddParanoia(paranoia, false);
            state.Think(Loc.T(thoughtsByDay[i]), 4.5f);
        }
    }
}
