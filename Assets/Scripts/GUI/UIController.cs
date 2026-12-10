using UnityEngine;
using UnityEngine.SceneManagement;

public class UIController : MonoBehaviour
{
    [SerializeField] private PlayerMovement _playerMovement;
    [SerializeField] private OPGrandma _opGrandma;
    [SerializeField] private GameObject _gameOverUI;
    [SerializeField] private GameObject _victoryUI;
    [SerializeField] private GameObject _snow;
    public GameObject _grandmaSpawn;
    public GameObject _grandma;
    void Start()
    {
        _playerMovement = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerMovement>();
        _gameOverUI.SetActive(false);
        _snow.SetActive(false);
    }

    void Update()
    {
        GameOver();
    }

    public void RestartGame()
    {
        _gameOverUI.SetActive(false);
        _victoryUI.SetActive(false);
        _snow.SetActive(false);
        _playerMovement.Lives = 4;
        _playerMovement.HandleCrush();
        _opGrandma._gameStarted = true;
        _opGrandma.GrandmaSpeed = 12f;
        Time.timeScale = 1f;
    }

    public void GameOver()
    {
        if (_playerMovement.Lives <= 0)
        {
            _gameOverUI.SetActive(true);
            Time.timeScale = 0f;
            _grandma.transform.position = _grandmaSpawn.transform.position;

        }
    }
    public void Victory()
    {
        Debug.Log("Victory");
        _opGrandma._gameStarted = false;
        _grandma.transform.position = _grandmaSpawn.transform.position;
        _snow.SetActive(true);
        _victoryUI.SetActive(true);
    }

    public void onMenuClick()
    {
        SceneManager.LoadScene("StartMenu");
    }
    public void onQuitClick()
    {
        Application.Quit();
        Debug.Log("Quit");
    }
}
