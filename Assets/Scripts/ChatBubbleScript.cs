using TMPro;
using UnityEngine;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Extensions;

[RequireComponent(typeof(Collider))]
public class LookAtCatChatTrigger : MonoBehaviour
{
    [Header("Chat Bubble UI")]
    [SerializeField] private GameObject chatBubblePanel;
    [SerializeField] private TMP_Text headerText;
    [SerializeField] private TMP_Text progressText;

    [Header("Message Settings")]
    [SerializeField] private string catName = "Kit";
    [SerializeField] private int locationsFound = 0;
    [SerializeField] private int totalLocations = 5;
    [SerializeField] private float maxLookDistance = 30f;

    [Header("Growth Settings")]
    [SerializeField] private GameObject kittenModel;
    [SerializeField] private GameObject grownUpModel;
    [SerializeField] private int locationsToGrowUp = 3;

    private bool isLookingAtCat;

    private void Start()
    {
        FirebaseUser currentUser = FirebaseAuth.DefaultInstance.CurrentUser;
        if (currentUser == null)
        {
            Debug.LogWarning("Cannot load cat name: no user is signed in.", this);
            return;
        }

        FirebaseDatabase.DefaultInstance
            .GetReference("players")
            .Child(currentUser.UserId)
            .Child("cat")
            .GetValueAsync()
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled || !task.Result.Exists || task.Result.Value == null)
                {
                    Debug.LogWarning("Could not load the cat name from the player's Firebase record.", this);
                    return;
                }

                catName = task.Result.Value.ToString();
                RefreshBubbleText(true);
            });
    }

    private void Awake()
    {
        EnsureTextReferences();
        ApplyGrowthState(locationsFound >= locationsToGrowUp);

        if (chatBubblePanel != null)
        {
            chatBubblePanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        isLookingAtCat = false;
        if (chatBubblePanel != null)
        {
            chatBubblePanel.SetActive(false);
        }
    }

    private void OnDisable()
    {
        SetBubbleVisible(false);
    }

    private void EnsureTextReferences()
    {
        if (headerText != null && progressText != null)
        {
            return;
        }

        TMP_Text[] foundTexts = chatBubblePanel != null
            ? chatBubblePanel.GetComponentsInChildren<TMP_Text>(true)
            : GetComponentsInChildren<TMP_Text>(true);

        if (foundTexts != null && foundTexts.Length > 0)
        {
            if (headerText == null)
            {
                headerText = foundTexts[0];
            }
            if (progressText == null && foundTexts.Length > 1)
            {
                progressText = foundTexts[1];
            }
        }
    }

    private void ApplyGrowthState(bool isGrownUp)
    {
        if (kittenModel != null)
        {
            kittenModel.SetActive(!isGrownUp);
        }
        if (grownUpModel != null)
        {
            grownUpModel.SetActive(isGrownUp);
        }
    }

    public void Initialize(GameObject panel, TMP_Text header, TMP_Text progress)
    {
        chatBubblePanel = panel;
        if (header != null) headerText = header;
        if (progress != null) progressText = progress;

        EnsureTextReferences();
        ApplyGrowthState(locationsFound >= locationsToGrowUp);

        if (chatBubblePanel != null)
        {
            chatBubblePanel.SetActive(false);
        }
    }

    // Call this from your Firebase callback/manager whenever locationsFound updates
    public void SetLocationProgress(int foundCount, int totalCount, bool isNewLocation = true)
    {
        locationsFound = Mathf.Clamp(foundCount, 0, totalCount);
        totalLocations = Mathf.Max(1, totalCount);

        ApplyGrowthState(locationsFound >= locationsToGrowUp);
        EnsureTextReferences();
        RefreshBubbleText(isNewLocation);
    }

    private void Update()
    {
        if (!gameObject.activeInHierarchy || chatBubblePanel == null)
        {
            return;
        }

        Camera activeCamera = Camera.main;
        if (activeCamera == null)
        {
            return;
        }

        Ray lookRay = new Ray(activeCamera.transform.position, activeCamera.transform.forward);
        bool hitCat = false;

        if (Physics.Raycast(lookRay, out RaycastHit hitInfo, maxLookDistance))
        {
            hitCat = hitInfo.transform == transform || hitInfo.transform.IsChildOf(transform);
        }

        SetBubbleVisible(hitCat);
    }

    private void SetBubbleVisible(bool visible)
    {
        if (isLookingAtCat == visible)
        {
            return;
        }

        isLookingAtCat = visible;

        if (chatBubblePanel != null)
        {
            chatBubblePanel.SetActive(visible);
        }

        if (visible)
        {
            EnsureTextReferences();
            RefreshBubbleText(true);
        }
    }

    private void RefreshBubbleText(bool isNewLocation)
    {
        int remaining = Mathf.Max(0, totalLocations - locationsFound);
        string header = isNewLocation ? "New location found!" : "Location already visited!";

        string body;
        if (remaining == 0)
        {
            body = $"{catName} is all grown up!";
        }
        else if (remaining == 1)
        {
            body = $"{catName} requires 1 more to grow up";
        }
        else
        {
            body = $"{catName} requires {remaining} more to grow up";
        }

        if (headerText != null && progressText != null)
        {
            headerText.text = header;
            progressText.text = body;
        }
        else if (headerText != null)
        {
            headerText.text = $"{header}\n{body}";
        }
        else if (progressText != null)
        {
            progressText.text = $"{header}\n{body}";
        }
        else
        {
            Debug.LogWarning("LookAtCatChatTrigger: No TMP_Text assigned or found on chat bubble.", this);
        }
    }
}