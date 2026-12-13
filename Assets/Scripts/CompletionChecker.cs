using UnityEngine;
using UnityEngine.SceneManagement;

public class CompletionChecker : MonoBehaviour
{
    private bool completionHandled;

    public void CheckLocations(int locationsFound)
    {
        if (completionHandled || locationsFound < 5)
        {
            return;
        }

        completionHandled = true;

        if (SceneManager.GetActiveScene().name == "MainMenu")
        {
            MainMenu mainMenu = FindObjectOfType<MainMenu>();
            if (mainMenu != null)
            {
                mainMenu.ShowWinScreen();
            }
            return;
        }

        SceneManager.LoadScene("MainMenu");
    }
}
