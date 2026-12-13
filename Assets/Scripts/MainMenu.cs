using TMPro;
using UnityEngine;
using Firebase.Auth;
using Firebase.Extensions;
using Firebase.Database;
using UnityEngine.SceneManagement;
using System;
using Firebase;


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

    // quick small script for audios 
    public AudioSource PopSound;
    public void PlayPop()
    {
        PopSound.Play();
        PopSound.time = .05f;
    }

    public AudioSource Meow;
    public void PlayMeow()
    {
        Meow.Play();
        Meow.time = .1f;
    }

    public void SignOut()
    {
        FirebaseAuth.DefaultInstance.SignOut();
        SceneManager.LoadScene("LogInSignUp");
        Debug.Log("User signed out");
    }
}
