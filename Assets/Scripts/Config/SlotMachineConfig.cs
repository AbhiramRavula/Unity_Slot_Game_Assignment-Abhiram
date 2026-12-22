using UnityEngine;

namespace SlotGame.Config
{
    /// <summary>
    /// Controls reel spin timing, physics-feel curves, and starting economy values.
    /// </summary>
    [CreateAssetMenu(fileName = "SlotMachineConfig", menuName = "Slot Game/Machine Config")]
    public class SlotMachineConfig : ScriptableObject
    {
        [Header("Economy")]
        public int startingCredits = 500;
        public int[] betSteps = { 10, 25, 50, 100 };
        public int defaultBetIndex = 0;

        [Header("Reel Spin Feel")]
        [Tooltip("Upward wind-up distance (in UI pixels) before the reel drops into a fast spin.")]
        public float anticipationOffset = 18f;
        public float anticipationDuration = 0.12f;

        [Tooltip("Vertical scroll speed during full-speed spin (UI pixels/sec).")]
        public float spinSpeed = 1900f;

        [Tooltip("Base spin duration for Reel 1 before stopping.")]
        public float baseSpinDuration = 1.1f;

        [Tooltip("Extra delay added per subsequent reel for staggered left-to-right stops.")]
        public float reelStopStagger = 0.42f;

        [Tooltip("Duration of the final deceleration + spring overshoot settle.")]
        public float settleDuration = 0.32f;

        [Tooltip("Overshoot curve: 0 -> >1 -> 1 creates a crisp mechanical snap when a reel locks in.")]
        public AnimationCurve settleCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 2.4f),
            new Keyframe(0.72f, 1.10f, 0.2f, -0.4f),
            new Keyframe(1f, 1f, -0.5f, 0f)
        );
    }
}
