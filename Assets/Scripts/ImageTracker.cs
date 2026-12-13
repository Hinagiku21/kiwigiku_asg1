using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageTracker : MonoBehaviour
{
    [SerializeField]
    private ARTrackedImageManager trackedImageManager;

    [SerializeField]
    private GameObject[] placeablePrefabs;

    [SerializeField]
    private string[] locationNames = new string[]
    {
        "Location 1", "Location 2", "Location 3", "Location 4", "Location 5"
    };

    private readonly Dictionary<string, GameObject> spawnedPrefabs = new Dictionary<string, GameObject>();
    private readonly Dictionary<GameObject, GameObject> spawnedObjects = new Dictionary<GameObject, GameObject>();
    private readonly HashSet<string> discoveredLocations = new HashSet<string>();
    private readonly Dictionary<string, bool> sessionFirstScanStatus = new Dictionary<string, bool>();

    private void Start()
    {
        if (trackedImageManager != null)
        {
            SetupPrefabs();
            trackedImageManager.trackablesChanged.AddListener(OnImageChanged);
        }
    }

    private void OnDestroy()
    {
        if (trackedImageManager != null)
        {
            trackedImageManager.trackablesChanged.RemoveListener(OnImageChanged);
        }
    }

    private void SetupPrefabs()
    {
        if (placeablePrefabs == null || placeablePrefabs.Length == 0)
        {
            return;
        }

        for (int i = 0; i < locationNames.Length; i++)
        {
            string key = locationNames[i];
            if (string.IsNullOrEmpty(key) || spawnedPrefabs.ContainsKey(key))
            {
                continue;
            }

            GameObject prefab = (i < placeablePrefabs.Length && placeablePrefabs[i] != null)
                ? placeablePrefabs[i]
                : placeablePrefabs[0];

            if (prefab == null)
            {
                continue;
            }

            GameObject newPrefab = Instantiate(prefab);
            newPrefab.name = $"{prefab.name}_{key}";
            newPrefab.SetActive(false);

            spawnedPrefabs.Add(key, newPrefab);
            spawnedObjects.Add(newPrefab, prefab);
        }
    }

    private void OnImageChanged(ARTrackablesChangedEventArgs<ARTrackedImage> eventArgs)
    {
        foreach (ARTrackedImage trackedImage in eventArgs.added)
        {
            UpdateImage(trackedImage);
        }

        foreach (ARTrackedImage trackedImage in eventArgs.updated)
        {
            UpdateImage(trackedImage);
        }

        foreach (KeyValuePair<TrackableId, ARTrackedImage> lostObj in eventArgs.removed)
        {
            if (lostObj.Value != null)
            {
                DisableImage(lostObj.Value);
            }
        }
    }

    private void DisableImage(ARTrackedImage trackedImage)
    {
        string imageName = trackedImage.referenceImage.name;
        if (!string.IsNullOrEmpty(imageName))
        {
            sessionFirstScanStatus.Remove(imageName);
            if (spawnedPrefabs.TryGetValue(imageName, out GameObject instance))
            {
                instance.transform.SetParent(null);
                instance.SetActive(false);
            }
        }
    }

    private void UpdateImage(ARTrackedImage trackedImage)
    {
        if (trackedImage == null)
        {
            return;
        }

        string imageName = trackedImage.referenceImage.name;
        if (string.IsNullOrEmpty(imageName) || !spawnedPrefabs.TryGetValue(imageName, out GameObject instance))
        {
            return;
        }

        if (trackedImage.trackingState == TrackingState.Limited || trackedImage.trackingState == TrackingState.None)
        {
            sessionFirstScanStatus.Remove(imageName);
            instance.transform.SetParent(null);
            instance.SetActive(false);
        }
        else if (trackedImage.trackingState == TrackingState.Tracking)
        {
            if (instance.transform.parent != trackedImage.transform)
            {
                instance.transform.SetParent(trackedImage.transform);

                if (spawnedObjects.TryGetValue(instance, out GameObject sourcePrefab))
                {
                    instance.transform.localPosition = sourcePrefab.transform.localPosition;
                    instance.transform.localRotation = sourcePrefab.transform.localRotation;
                }
            }

            if (!sessionFirstScanStatus.TryGetValue(imageName, out bool isNewForCurrentScan))
            {
                bool isFirstTimeEver = discoveredLocations.Add(imageName);
                isNewForCurrentScan = isFirstTimeEver;
                sessionFirstScanStatus[imageName] = isNewForCurrentScan;
            }

            LookAtCatChatTrigger trigger = instance.GetComponentInChildren<LookAtCatChatTrigger>(true);
            if (trigger != null)
            {
                trigger.SetLocationProgress(discoveredLocations.Count, locationNames.Length, isNewForCurrentScan);
            }

            if (!instance.activeSelf)
            {
                instance.SetActive(true);
            }
        }
    }
}