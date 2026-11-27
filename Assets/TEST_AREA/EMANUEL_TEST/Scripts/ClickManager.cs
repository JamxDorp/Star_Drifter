using UnityEngine;
using UnityEngine.InputSystem;

public class ClickManager : MonoBehaviour
{
    public static ClickManager Instance { get; private set; }

    [SerializeField] private Camera clickCamera = null;

    private IClickable currentClicked = null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (clickCamera == null)
            clickCamera = Camera.main;
    }

    private void Update()
    {
        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 screenPosition = Mouse.current.position.ReadValue();
            ClickAt(screenPosition);
        }
    }

    private void ClickAt(Vector2 screenPosition)
    {
        if (clickCamera == null)
            return;

        Vector3 worldPosition = clickCamera.ScreenToWorldPoint(screenPosition);
        worldPosition.z = 0f;

        Collider2D hit = Physics2D.OverlapPoint(worldPosition);
        if (hit != null)
        {
            IClickable clickable = hit.GetComponent<IClickable>();
            if (clickable != null)
            {
                Click(clickable);
                return;
            }
        }

        Unclick();
    }

    public void Click(IClickable clickable)
    {
        if (currentClicked == clickable)
            return;

        currentClicked?.OnUnclicked();
        currentClicked = clickable;
        currentClicked?.OnClicked();
    }

    public void Unclick()
    {
        currentClicked?.OnUnclicked();
        currentClicked = null;
    }
}