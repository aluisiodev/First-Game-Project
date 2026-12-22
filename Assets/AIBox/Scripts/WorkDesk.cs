using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// The work desk: the player sits on the chair and "connects" to the desk.
    /// Nothing opens on top of the screen: the view is still the game's, facing the notebook (online) and her CRT (offline),
    /// side by side. Both contents show up on the models' own screens and the player clicks and types straight on them.
    /// Mouse wheel (outside scrollable areas) or right button: gets closer to the screen under the cursor / back to the desk view.
    /// Esc stands up (except in the middle of the daily).
    /// </summary>
    public class WorkDesk : Interactable
    {
        [Tooltip("Sitting view: both screens in full.")]
        public Transform viewPoint;
        [Tooltip("Close to the notebook (to read better).")]
        public Transform notebookView;
        [Tooltip("Close to her CRT.")]
        public Transform pcView;
        public WorkNotebook notebook;
        public LumeComputer lumeComputer;
        public GameState state;
        [Tooltip("Time for the camera to arrive before the screens are unlocked.")]
        public float openDelay = 0.35f;

        FirstPersonController player;
        float openAt = -1f;
        bool seated;
        Transform currentView;
        readonly List<RaycastResult> hits = new List<RaycastResult>();

        public bool IsSeated => seated;
        public override string Action => "Sentar à mesa (notebook + PC dela)";
        public override bool UsesKeyboard => true;
        public override bool CanLeaveFocus => notebook == null || notebook.CanLeaveFocus;
        public override string FocusHint => state != null && state.callInProgress
            ? "Em chamada: escolha uma resposta (1 a 5)"
            : "Clique nas telas para usar  ·  roda do mouse / botão direito: aproximar  ·  Esc: levantar";

        void Start()
        {
            if (state == null) state = FindAnyObjectByType<GameState>();
        }

        public override void Interact(FirstPersonController who)
        {
            player = who;
            if (who.Focused == this && seated) return;
            currentView = viewPoint != null ? viewPoint : transform;
            who.Focus(this, currentView, true);
            openAt = Time.time + openDelay;
        }

        public override void OnFocusLost()
        {
            openAt = -1f;
            seated = false;
            if (notebook != null) notebook.OnFocusLost();
            if (lumeComputer != null) lumeComputer.OnFocusLost();
        }

        void Update()
        {
            if (openAt > 0f && Time.time >= openAt)
            {
                openAt = -1f;
                if (player == null || player.Focused != this) return;
                seated = true;
                UIKit.EnsureEventSystem();
                if (notebook != null) notebook.OpenAtDesk(player);
                if (lumeComputer != null) lumeComputer.OpenAtDesk(player);
            }
            if (seated && player != null && player.Focused == this) ReadZoom();
        }

        // =====================================================================
        // Getting closer to a screen
        // =====================================================================
        void ReadZoom()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 pos = mouse.position.ReadValue();
            float scrollBy = mouse.scroll.ReadValue().y;
            bool toggle = mouse.rightButton.wasPressedThisFrame;
            bool near = currentView != viewPoint;
            // With the notebook up close, the right button on the screen belongs to the OS (desktop menu).
            if (toggle && near && currentView == notebookView && notebook != null && notebook.UsesRightButton(pos)) toggle = false;
            if (scrollBy == 0f && !toggle) return;
            if (scrollBy != 0f && OverScrollableArea(pos)) return; // the wheel scrolls the chat / the code

            bool moveCloser = toggle ? !near : scrollBy > 0f;
            if (moveCloser) JumpTo(ScreenUnderCursor(pos));
            else JumpTo(viewPoint);
        }

        /// <summary>Gets closer to the given screen (or goes back to the desk view).</summary>
        public void JumpTo(Transform view)
        {
            if (view == null || player == null || player.Focused != this) return;
            currentView = view;
            player.ChangeFocusPoint(view);
        }

        Transform ScreenUnderCursor(Vector2 pos)
        {
            var cam = PixelEffect.CameraForClicks();
            if (cam != null && lumeComputer != null && lumeComputer.WorldArea != null &&
                RectTransformUtility.RectangleContainsScreenPoint(lumeComputer.WorldArea, pos, cam)) return pcView;
            if (cam != null && notebook != null && notebook.WorldArea != null &&
                RectTransformUtility.RectangleContainsScreenPoint(notebook.WorldArea, pos, cam)) return notebookView;
            // Outside the screens: the side of the view decides (notebook on the left, CRT on the right).
            return pos.x < Screen.width * 0.5f ? notebookView : pcView;
        }

        bool OverScrollableArea(Vector2 pos)
        {
            if (EventSystem.current == null) return false;
            var data = new PointerEventData(EventSystem.current) { position = pos };
            hits.Clear();
            EventSystem.current.RaycastAll(data, hits);
            foreach (var a in hits)
            {
                var r = a.gameObject.GetComponentInParent<ScrollRect>();
                if (r != null && r.content != null && r.viewport != null && r.content.rect.height > r.viewport.rect.height + 1f) return true;
            }
            return false;
        }
    }
}
