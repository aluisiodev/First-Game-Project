using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// Editor only, outside Play: shows the contents of the notebook and of her terminal on the models' screens,
    /// to see the result in the Scene/Game views without running the game. None of this is saved in the scene.
    /// </summary>
    [ExecuteAlways]
    public class ScreenPreview : MonoBehaviour
    {
        public WorkNotebook notebook;
        public LumeComputer lumeComputer;
        [Tooltip("Turn off to see the screens as they are before the game builds their content.")]
        public bool show = true;

#if UNITY_EDITOR
        bool scheduled;

        void OnEnable()
        {
            if (Application.isPlaying) return;
            ScheduleEvent();
        }

        void OnValidate()
        {
            if (Application.isPlaying) return;
            ScheduleEvent();
        }

        void ScheduleEvent()
        {
            if (scheduled) return;
            scheduled = true;
            // Building UI during OnEnable/OnValidate raises an error in the editor: waits for the next tick.
            UnityEditor.EditorApplication.delayCall += Build;
        }

        void Build()
        {
            scheduled = false;
            if (this == null || Application.isPlaying || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!isActiveAndEnabled || !show) { Clear(); return; }
            if (notebook != null) notebook.BuildPreview();
            if (lumeComputer != null) lumeComputer.BuildPreview();
            UnityEditor.SceneView.RepaintAll();
        }

        void OnDisable() => Clear();

        void Clear()
        {
            if (Application.isPlaying) return;
            if (notebook != null) notebook.ClearPreview();
            if (lumeComputer != null) lumeComputer.ClearPreview();
        }
#endif
    }
}
