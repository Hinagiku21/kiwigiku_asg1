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

    // win screen
    public GameObject winScreen;
    public GameObject NavBar;
    public GameObject MenuScreen;
    public TMP_Text winScreenText;

    private void Start()
    {
        var user = FirebaseAuth.DefaultInstance.CurrentUser;
        if (user == null)
        {
            Debug.LogError("Cannot load player information: no user is signed in.");
            return;
        }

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

                if (player.locations >= 5)
                {
                    ShowWinScreen();
                }
            });
    }

    public void ShowWinScreen()
    {
        winScreen.SetActive(true);
        NavBar.SetActive(false);
        MenuScreen.SetActive(false);

        FirebaseDatabase.DefaultInstance
            .GetReference("players")
            .Child(FirebaseAuth.DefaultInstance.CurrentUser.UserId)
            .GetValueAsync()
            .ContinueWithOnMainThread(task =>
            {
                var json = task.Result.GetRawJsonValue();
                var player = JsonUtility.FromJson<Player>(json);
        winScreenText.text = $"5/5 Locations Found!\n{player.cat} is all grown up. Thank you for playing. ^w^";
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
