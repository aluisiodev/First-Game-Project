using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// The apartment door: opens to the 22nd floor hallway (penthouse).
    /// It really opens, but the protagonist does not go down: the elevator and the stairs only give thoughts.
    /// </summary>
    public class ApartmentDoor : InteractiveDoor
    {
        public GameState state;
        int dayOpened;

        public override string Action => open ? Loc.T("House/action.close_door") : Loc.T("House/action.open_apartment");

        public override void Interact(FirstPersonController player)
        {
            base.Interact(player);
            if (!open || state == null || dayOpened == state.day) return;
            dayOpened = state.day;
            state.Think(state.day switch
            {
                1 => Loc.T("House/thought.apartment.day1"),
                2 => Loc.T("House/thought.apartment.day2"),
                _ => Loc.T("House/thought.apartment.day3"),
            }, 4.5f);
        }
    }
}
