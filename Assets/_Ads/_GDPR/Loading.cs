using UnityEngine;
using UnityEngine.SceneManagement;

public class Loading : MonoBehaviour
{
    [SerializeField] private float _splashDelay = 2f;
    [SerializeField] private float _loadingIconRotateSpeed = 200f;
    [SerializeField] private Transform _loadingIcon = null;

    private void Start()
    {
        Invoke("StartGame", _splashDelay);
    }

    private void Update()
    {
        if (Application.isEditor)
        {
            if (Input.GetKeyDown(KeyCode.Delete))
                PlayerPrefs.DeleteAll();
        }

        RotateLoadingIcon();
    }

    private void RotateLoadingIcon()
    {
        _loadingIcon.Rotate(Vector3.forward * Time.deltaTime * -_loadingIconRotateSpeed, Space.World);
    }

    private void StartGame()
    {
        SceneManager.LoadScene(1);
    }
}
