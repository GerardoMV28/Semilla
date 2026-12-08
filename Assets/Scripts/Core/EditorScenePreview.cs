using UnityEngine;

namespace MisionBotanica.Core
{
    /// <summary>
    /// Marks visual layout containers (Tilemaps, Prefabs, and scene props) authored for
    /// Unity Editor inspection in Scene View. Automatically hides on Play so runtime
    /// level managers take full control without duplicate colliders or sprites.
    /// </summary>
    public class EditorScenePreview : MonoBehaviour
    {
        private void Awake()
        {
            if (Application.isPlaying)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
