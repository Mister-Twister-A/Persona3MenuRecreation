using UnityEngine;
using UnityEngine.Playables;

public class UIContoller : MonoBehaviour
{


    [SerializeField] private PlayableDirector startDirector;
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Q))
        {
            Debug.Log("pressed");
            startDirector.time = 0;
            startDirector.Play();
        }
    }
}
