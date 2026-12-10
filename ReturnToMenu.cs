using UnityEngine;
using UnityEngine.SceneManagement;

namespace DSG.VR
{
    /// <summary>Loads the start menu again. Used by the "Back to menu" button in the test room.</summary>
    public class ReturnToMenu : MonoBehaviour
    {
        public string menuSceneName = "StartMenu";

        public void BackToMenu()
        {
            SceneManager.LoadScene(menuSceneName);
        }
    }
}
