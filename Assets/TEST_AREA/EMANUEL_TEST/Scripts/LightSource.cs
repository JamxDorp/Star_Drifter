using UnityEngine;

public class LightSource : MonoBehaviour, IClickable
{
    [SerializeField] public bool isOn = false;
    [SerializeField] public GameObject starLinkedToIt = null;
    [SerializeField] private bool isClicked = false;

    public void Awake()
    {
        if (starLinkedToIt == null)
        {
            Debug.Log("LightSource is not linked to a star.");
        }
    }

    public void OnClicked()
    {
        Debug.Log("LightSource clicked");
        isClicked = true;
    }

    public void OnUnclicked()
    {
        Debug.Log("LightSource unclicked");
        isClicked = false;
    }
}