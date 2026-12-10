using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameObject _creditsMenu;
    [SerializeField] private GameObject _howToPlayMenu;
    [SerializeField] private GameObject _mainMenuHolder;
    public void StartNewGame()
    {
        SceneManager.LoadScene("SampleScene");
    }
    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Quit");
    }

    public void onCreditsClicked()
    {
        _creditsMenu.SetActive(false);
        _mainMenuHolder.SetActive(true);
    }
    public void onBackToMenu()
    {
        _creditsMenu.SetActive(true);
        _mainMenuHolder.SetActive(false);
    }
    public void onHowToPlayClicked()
    {
        _howToPlayMenu.SetActive(true);
        _creditsMenu.SetActive(false);
    }
    public void onBackToMenuFromHowToPlay()
    {
        _howToPlayMenu.SetActive(false);
        _creditsMenu.SetActive(true);
    }

}
