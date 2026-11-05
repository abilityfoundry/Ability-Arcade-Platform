using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

/// <summary>
/// Spawns world-space arrows at Street View neighbor headings and wires navigation.
/// Place this on a scene GameObject and assign references.
/// </summary>
public class StreetViewArrowSpawner : MonoBehaviour
{
    [Header("References")]
    public GoogleStreetViewReal360 streetView;
    public Transform playerCamera; // Typically Camera.main.transform
    public Transform arrowPrefab;  // A simple arrow mesh/prefab with collider

    [Header("Placement")]
    public float ringRadius = 2.0f;
    public float yOffset = 0.0f;   // Offset relative to camera height
    public float headingOffsetDeg = 0.0f; // Optional global correction (mapping offset)

    private readonly List<Transform> spawned = new List<Transform>();
    [Header("Gaze Hold")]
    public bool enableGazeHold = true;
    public float gazeStartDelay = 0.2f;
    public float gazeHoldDuration = 0.8f;
    public float maxGazeDistance = 50f;
    public LayerMask gazeRaycastMask = Physics.DefaultRaycastLayers;
    public bool debugDrawRay = true;
    public Color debugRayDefault = new Color(1f, 0.92f, 0.16f, 1f); // Yellow
    public Color debugRayHitSelf = Color.green;
    public Color debugRayHitOther = Color.red;

    private void OnEnable()
    {
        if (streetView != null) streetView.OnNeighborsUpdated += RefreshArrows;
    }

    private void OnDisable()
    {
        if (streetView != null) streetView.OnNeighborsUpdated -= RefreshArrows;
    }

    public void RefreshArrows()
    {
        // Cleanup
        for (int i = 0; i < spawned.Count; i++)
        {
            if (spawned[i] != null) Destroy(spawned[i].gameObject);
        }
        spawned.Clear();

        if (streetView == null || streetView.neighborLinks == null || streetView.neighborLinks.Count == 0) return;
        if (playerCamera == null)
        {
            var cam = Camera.main;
            if (cam != null) playerCamera = cam.transform;
        }
        if (playerCamera == null || arrowPrefab == null) return;

        Vector3 basePos = playerCamera.position + new Vector3(0f, yOffset, 0f);
        float panoHeading = streetView != null ? streetView.currentPanoHeadingDeg : 0f; // north-0
        // Skybox rotation may shift visual forward; include if available
        float skyboxRotationDeg = 0f;
        var mat = RenderSettings.skybox;
        if (mat != null && mat.HasProperty("_Rotation"))
        {
            skyboxRotationDeg = mat.GetFloat("_Rotation");
        }
        for (int i = 0; i < streetView.neighborLinks.Count; i++)
        {
            var link = streetView.neighborLinks[i];
            // Relative bearing: link (north-0) minus pano (north-0), then add skybox/material rotation and user offset
            float relative = Normalize360(link.heading - panoHeading);
            float yaw = Normalize360(relative + skyboxRotationDeg + headingOffsetDeg);
            Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 worldPos = basePos + dir * ringRadius;

            Transform arrow = Instantiate(arrowPrefab, worldPos, Quaternion.identity, transform);
            arrow.rotation = Quaternion.LookRotation(dir, Vector3.up);

            // Attach interaction
            var interact = arrow.GetComponent<StreetViewArrowInteract>();
            if (interact == null) interact = arrow.gameObject.AddComponent<StreetViewArrowInteract>();
            interact.spawner = this;
            interact.neighborIndex = i;
            interact.playerCamera = playerCamera;
            interact.enableGazeHold = enableGazeHold;
            interact.gazeStartDelay = gazeStartDelay;
            interact.gazeHoldDuration = gazeHoldDuration;
            interact.maxGazeDistance = maxGazeDistance;
            interact.gazeRaycastMask = gazeRaycastMask;
            interact.debugDrawRay = debugDrawRay;
            interact.debugRayDefault = debugRayDefault;
            interact.debugRayHitSelf = debugRayHitSelf;
            interact.debugRayHitOther = debugRayHitOther;

            // Bind the HoldIndicator Image by name
            UnityEngine.UI.Image holdImg = null;
            var t = arrow.Find("HoldIndicator");
            if (t != null) holdImg = t.GetComponent<UnityEngine.UI.Image>();
            if (holdImg == null)
            {
                // Fallback: find a Transform named HoldIndicator in the child hierarchy
                var images = arrow.GetComponentsInChildren<UnityEngine.UI.Image>(true);
                for (int k = 0; k < images.Length; k++)
                {
                    if (images[k] != null && images[k].name == "HoldIndicator") { holdImg = images[k]; break; }
                }
            }
            interact.holdImage = holdImg;

            spawned.Add(arrow);
        }
    }

    private static float Normalize360(float deg)
    {
        return (deg % 360f + 360f) % 360f;
    }

    public void GoToNeighbor(int index)
    {
        if (streetView == null) return;
        streetView.NavigateToNeighbor(index);
    }
}

/// <summary>
/// Simple click handler to trigger navigation when the arrow is clicked (via Physics raycast + IPointerClickHandler setups).
/// </summary>
public class StreetViewArrowInteract : MonoBehaviour, IPointerClickHandler
{
    public StreetViewArrowSpawner spawner;
    public int neighborIndex;
    [HideInInspector] public Transform playerCamera;
    [HideInInspector] public bool enableGazeHold = true;
    [HideInInspector] public float gazeStartDelay = 0.2f;
    [HideInInspector] public float gazeHoldDuration = 0.8f;
    [HideInInspector] public float maxGazeDistance = 50f;
    [HideInInspector] public LayerMask gazeRaycastMask = Physics.DefaultRaycastLayers;
    [HideInInspector] public UnityEngine.UI.Image holdImage;
    [HideInInspector] public bool debugDrawRay = false;
    [HideInInspector] public Color debugRayDefault = Color.yellow;
    [HideInInspector] public Color debugRayHitSelf = Color.green;
    [HideInInspector] public Color debugRayHitOther = Color.red;

    private float gazeTimer = 0f;
    private float holdTimer = 0f;
    private bool isGazing = false;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (spawner != null) spawner.GoToNeighbor(neighborIndex);
    }

    private void OnEnable()
    {
        ResetGaze();
    }

    private void OnDisable()
    {
        ResetGaze();
    }

    private void ResetGaze()
    {
        gazeTimer = 0f;
        holdTimer = 0f;
        isGazing = false;
        if (holdImage != null)
        {
            holdImage.fillAmount = 0f;
            var cg = holdImage.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 0f;
        }
    }

    private void Update()
    {
        if (!enableGazeHold || playerCamera == null) return;
        // Raycast toward the arrow from the screen center or camera forward direction
        Vector3 origin = playerCamera.position;
        Vector3 dir = playerCamera.forward;
        Ray ray = new Ray(origin, dir);
        bool hitSelf = false;
        if (Physics.Raycast(ray, out RaycastHit hit, maxGazeDistance, gazeRaycastMask, QueryTriggerInteraction.Collide))
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                hitSelf = true;
            }
            if (debugDrawRay)
            {
                Debug.DrawRay(origin, dir * hit.distance, hitSelf ? debugRayHitSelf : debugRayHitOther);
            }
        }
        else if (debugDrawRay)
        {
            Debug.DrawRay(origin, dir * maxGazeDistance, debugRayDefault);
        }

        if (hitSelf)
        {
            if (!isGazing)
            {
                isGazing = true;
                gazeTimer = 0f;
                holdTimer = 0f;
                if (holdImage != null)
                {
                    var cg = holdImage.GetComponent<CanvasGroup>();
                    if (cg != null) cg.alpha = 1f;
                }
            }
            else
            {
                if (gazeTimer < gazeStartDelay)
                {
                    gazeTimer += Time.deltaTime;
                    if (holdImage != null) holdImage.fillAmount = 0f;
                }
                else
                {
                    holdTimer += Time.deltaTime;
                    if (holdImage != null)
                    {
                        float t = Mathf.Clamp01(holdTimer / Mathf.Max(0.01f, gazeHoldDuration));
                        holdImage.fillAmount = t;
                    }
                    if (holdTimer >= Mathf.Max(0.01f, gazeHoldDuration))
                    {
                        // Trigger navigation
                        if (spawner != null) spawner.GoToNeighbor(neighborIndex);
                        ResetGaze();
                    }
                }
            }
        }
        else if (isGazing)
        {
            // Interrupt and reset when gaze leaves
            ResetGaze();
        }
    }
}


