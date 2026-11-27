using UnityEngine;
using UnityEngine.SceneManagement;

namespace LightSwitch
{
    /// <summary>A button target that opens another scene by name (used by "Back to Causal Lab" in the Neuron warm-up).</summary>
    public class SceneLink : MonoBehaviour
    {
        public void Load(string sceneName) => SceneManager.LoadScene(sceneName);
    }
}
