using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class PreparationAbsorption : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Camera inputCamera;
    [SerializeField] private LayerMask raycastLayers = Physics.DefaultRaycastLayers;

    private PreparationUnitView draggedUnit;
    private Vector3 startPosition;
    private Vector3 dragOffset;
    private Plane dragPlane;
    private bool buttonHeld;

    private void Update()
    {
        Mouse mouse = Mouse.current;
        bool wasHeld = buttonHeld;
        buttonHeld = mouse != null && mouse.leftButton.isPressed;
        if (gameManager == null || inputCamera == null || mouse == null
            || gameManager.CurrentPhase != RoundPhase.Preparation)
        {
            CancelDrag();
            return;
        }

        Vector2 position = mouse.position.ReadValue();
        if (draggedUnit == null)
        {
            if (buttonHeld && !wasHeld)
            {
                BeginDrag(position);
            }

            return;
        }

        if (!draggedUnit.isActiveAndEnabled || draggedUnit.Run != gameManager.State)
        {
            CancelDrag();
        }
        else if (!buttonHeld)
        {
            Drop(position);
        }
        else
        {
            Ray ray = inputCamera.ScreenPointToRay(position);
            if (dragPlane.Raycast(ray, out float distance))
            {
                draggedUnit.transform.position = ray.GetPoint(distance) + dragOffset;
            }
        }
    }

    private void BeginDrag(Vector2 position)
    {
        PreparationUnitView view = FindUnit(position);
        if (view == null)
        {
            return;
        }

        startPosition = view.transform.position;
        dragPlane = new Plane(inputCamera.transform.forward, startPosition);
        Ray ray = inputCamera.ScreenPointToRay(position);
        if (dragPlane.Raycast(ray, out float distance))
        {
            dragOffset = startPosition - ray.GetPoint(distance);
            draggedUnit = view;
        }
    }

    private void Drop(Vector2 position)
    {
        PreparationUnitView target = FindUnit(position);
        if (target == null || !gameManager.TryAbsorb(target.Unit.InstanceId, draggedUnit.Unit.InstanceId))
        {
            CancelDrag();
            return;
        }

        GameObject material = draggedUnit.gameObject;
        draggedUnit = null;
        material.SetActive(false);
        Destroy(material);
        target.RefreshStats();
    }

    private PreparationUnitView FindUnit(Vector2 position)
    {
        if (!inputCamera.pixelRect.Contains(position))
        {
            return null;
        }

        Ray ray = inputCamera.ScreenPointToRay(position);
        float nearestDistance = float.PositiveInfinity;
        PreparationUnitView nearest = null;
        foreach (RaycastHit hit in Physics.RaycastAll(ray, inputCamera.farClipPlane, raycastLayers))
        {
            PreparationUnitView view = hit.collider.GetComponentInParent<PreparationUnitView>();
            if ((draggedUnit != null && view == draggedUnit) || hit.distance >= nearestDistance)
            {
                continue;
            }

            nearestDistance = hit.distance;
            nearest = view;
        }

        return nearest != null && nearest.isActiveAndEnabled && nearest.Run == gameManager.State
            ? nearest
            : null;
    }

    private void CancelDrag()
    {
        if (draggedUnit != null)
        {
            draggedUnit.transform.position = startPosition;
            draggedUnit = null;
        }
    }

    private void OnDisable()
    {
        CancelDrag();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            CancelDrag();
        }
    }
}
