using System;
using UnityEngine;

public class BaSoundSystems : MonoBehaviour
{
    private void Awake()
    {
        gameObject.transform.parent = null;
        DontDestroyOnLoad(gameObject);
    }
}
