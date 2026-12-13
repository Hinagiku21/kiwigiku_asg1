using TMPro;
using UnityEngine;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Extensions;
using UnityEngine.SceneManagement;


public class MainMenu : MonoBehaviour
{
    public TMP_Text playerInfoText;
    public TMP_Text catnameText;
    public TMP_Text locationsText;

    private void Start()
    {
        FirebaseDatabase.DefaultInstance
            .GetReference("players")
            .Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
            .GetValueAsync()
            .ContinueWithOnMainThread(task =>
            {
                var json = task.Result.GetRawJsonValue();
                var player = JsonUtility.FromJson<Player>(json);
                if (player == null)
                {
                    // default values if there is no player data
                    playerInfoText.text = $"Name: Bob\nCat Name: Kit\nLocations: 0/5";
                    catnameText.text = $"Kit";
                    locationsText.text = $"Locations: 0/5";
                    return;
                }

                playerInfoText.text = $"Name: {player.user}\nCat Name: {player.cat}\nLocations: {player.locations}/5";
                catnameText.text = $"{player.cat}";
                locationsText.text = $"{player.locations}/5 Locations found";
            });
    }

    public void openCamera()
    {
        SceneManager.LoadScene("SampleScene");
    }
}
