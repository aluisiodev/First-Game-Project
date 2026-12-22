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

        public override string Action => open ? "Fechar a porta" : "Abrir a porta (corredor do prédio)";

        public override void Interact(FirstPersonController player)
        {
            base.Interact(player);
            if (!open || state == null || dayOpened == state.day) return;
            dayOpened = state.day;
            state.Think(state.day switch
            {
                1 => "Faz 41 dias que eu não passo desta porta. O corredor tem cheiro de desinfetante.",
                2 => "Lá embaixo tem o Conselho, câmera em todo poste, gente. Aqui em cima tem ela.",
                _ => "Segunda-feira essa porta vai abrir pelo lado de fora.",
            }, 4.5f);
        }
    }
}
