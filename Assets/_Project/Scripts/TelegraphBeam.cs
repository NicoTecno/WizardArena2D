using UnityEngine;

public class TelegraphBeam : MonoBehaviour
{
    [Header("Detección de Paredes")]
    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private float maxDistance = 50f;

    private Vector3 originPosition;

    private void Start()
    {
        originPosition = transform.position;
    }

    private void Update()
    {
        // Origen fijo desde el centro de la torreta
        Vector3 rayOrigin = transform.parent != null ? transform.parent.position : originPosition;

        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, transform.right, maxDistance, wallLayer);
        float currentMaxDistance = (hit.collider != null) ? hit.distance : maxDistance;

        Vector3 scale = transform.localScale;
        scale.x = currentMaxDistance;
        transform.localScale = scale;

        if (transform.parent != null)
        {
            transform.localPosition = Vector3.right * (currentMaxDistance / 2f);
        }
        else
        {
            transform.position = originPosition + transform.right * (currentMaxDistance / 2f);
        }
    }
}