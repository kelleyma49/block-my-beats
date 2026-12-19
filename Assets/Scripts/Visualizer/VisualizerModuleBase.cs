using UnityEngine;

namespace Lumines.Visualizer
{
    /// <summary>
    /// Base class for modular 3D background visualizations driven by VisualizerInputHub.
    /// </summary>
    public abstract class VisualizerModuleBase : MonoBehaviour
    {
        public abstract string DisplayName { get; }
        public abstract void BuildSceneGeometry();
        public abstract void UpdateVisualizer(VisualizerInputHub hub, float dt, float elapsedTime);

        public virtual void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }
    }
}
