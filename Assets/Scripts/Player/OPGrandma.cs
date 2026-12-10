using NUnit.Framework;
using UnityEngine;

public class OPGrandma : MonoBehaviour
{
    public float GrandmaSpeed;
    public bool _gameStarted;

    void Start()
    {

    }

    void Update()
    {
        if (_gameStarted)
        {
            transform.Translate(Vector3.right * GrandmaSpeed * Time.deltaTime);
        }
    }

}
