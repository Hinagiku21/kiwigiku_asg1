using System.Collections.Generic;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Extensions;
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
    private CompletionChecker completionChecker;

    [SerializeField]
    private string[] locationNames = new string[]
    {
        "Location 1", "Location 2", "Location 3", "Location 4", "Location 5"
    };

    private readonly Dictionary<string, GameObject> spawnedPrefabs = new Dictionary<string, GameObject>();
    private readonly Dictionary<GameObject, GameObject> spawnedObjects = new Dictionary<GameObject, GameObject>();
    private readonly HashSet<string> processingLocations = new HashSet<string>();

    private void Start()
    {
        if (completionChecker == null)
        {
            completionChecker = GetComponent<CompletionChecker>();
        }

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
        if (!string.IsNullOrEmpty(imageName) && spawnedPrefabs.TryGetValue(imageName, out GameObject instance))
        {
            instance.transform.SetParent(null);
            instance.SetActive(false);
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

            if (!instance.activeSelf)
            {
                instance.SetActive(true);
            }

            SyncLocationWithFirebase(imageName, instance);
        }
    }

    private void SyncLocationWithFirebase(string imageName, GameObject instance)
    {
        if (processingLocations.Contains(imageName))
        {
            return;
        }

        FirebaseUser currentUser = FirebaseAuth.DefaultInstance.CurrentUser;
        if (currentUser == null)
        {
            return;
        }

        processingLocations.Add(imageName);
        DatabaseReference playerRef = FirebaseDatabase.DefaultInstance
            .GetReference("players")
            .Child(currentUser.UserId);

        playerRef.Child("visitedLocations").Child(imageName).GetValueAsync()
            .ContinueWithOnMainThread(visitTask =>
            {
                if (visitTask.IsFaulted || visitTask.IsCanceled)
                {
                    processingLocations.Remove(imageName);
                    return;
                }

                bool alreadyVisited = visitTask.Result.Exists && visitTask.Result.Value != null;
                bool isNewLocation = !alreadyVisited;

                if (!alreadyVisited)
                {
                    playerRef.Child("visitedLocations").Child(imageName).SetValueAsync(true);
                    playerRef.Child("locations").RunTransaction(mutableData =>
                    {
                        long currentCount = 0;
                        if (mutableData.Value != null && long.TryParse(mutableData.Value.ToString(), out long parsed))
                        {
                            currentCount = parsed;
                        }
                        mutableData.Value = Mathf.Min((int)currentCount + 1, locationNames.Length);
                        return TransactionResult.Success(mutableData);
                    }).ContinueWithOnMainThread(txTask =>
                    {
                        processingLocations.Remove(imageName);
                        int updatedCount = 0;
                        if (txTask.IsCompletedSuccessfully && txTask.Result.Value != null &&
                            int.TryParse(txTask.Result.Value.ToString(), out int newCount))
                        {
                            updatedCount = newCount;
                        }
                        PushProgressToTrigger(instance, updatedCount, true);
                    });
                }
                else
                {
                    playerRef.Child("locations").GetValueAsync().ContinueWithOnMainThread(countTask =>
                    {
                        processingLocations.Remove(imageName);
                        int currentCount = 0;
                        if (countTask.IsCompletedSuccessfully && countTask.Result.Value != null &&
                            int.TryParse(countTask.Result.Value.ToString(), out int parsedCount))
                        {
                            currentCount = parsedCount;
                        }
                        PushProgressToTrigger(instance, currentCount, false);
                    });
                }
            });
    }

    private void PushProgressToTrigger(GameObject instance, int foundCount, bool isNewLocation)
    {
        if (completionChecker != null)
        {
            completionChecker.CheckLocations(foundCount);
        }

        if (instance == null)
        {
            return;
        }

        LookAtCatChatTrigger trigger = instance.GetComponentInChildren<LookAtCatChatTrigger>(true);
        if (trigger != null)
        {
            trigger.SetLocationProgress(foundCount, locationNames.Length, isNewLocation);
        }
    }
}