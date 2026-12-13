using TMPro;
using UnityEngine;
using Firebase.Auth;
using Firebase.Extensions;
using Firebase.Database;
using UnityEngine.SceneManagement;
using System;
using Firebase;

public class MyAuthScript : MonoBehaviour
{
    // inputs
    public TMP_InputField loginEmail;
    public TMP_InputField loginPassword;
    public TMP_InputField email;
    public TMP_InputField catname;
    public TMP_InputField username;
    public TMP_InputField password;
    public TMP_Text errorMessage;
    private bool signingUp;

    public void Start()
    {
        FirebaseAuth.DefaultInstance.StateChanged += AuthStateChangedHandler;
    }

    public void AuthStateChangedHandler(object sender, EventArgs args)
    {
        // check if user is logged in
        if (FirebaseAuth.DefaultInstance.CurrentUser != null)
        {
            Debug.Log($"Current user is: {FirebaseAuth.DefaultInstance.CurrentUser.Email}");

            // if alr logged in, switch to game scene
            SceneManager.LoadScene("MainMenu");

            // if already logged in, stop
            continue;
        }
        else
        {
            Debug.Log("User is not logged in");
            SceneManager.LoadScene("LogInSignUp");
        }
    }

    public void clearError()
    {
        // Clear error msg
        errorMessage.text = "";
    }

    private bool CheckInputs()
    {
        clearError();

        // changes which gets checked depending on whether user is signing up or logging in
        var inputEmail = signingUp ? email : loginEmail;
        var inputPassword = signingUp ? password : loginPassword;

        if (inputEmail.text.Length == 0)
        {
            errorMessage.text = "Please enter an email address.";
            return false;
        }
        // check if valid email address
        else if (!System.Text.RegularExpressions.Regex.IsMatch(
            inputEmail.text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            errorMessage.text = "Invalid email address.";
            return false;
        }
        else if (inputPassword.text.Length == 0)
        {
            errorMessage.text = "Please enter a password.";
            return false;
        }
        else if (signingUp && inputPassword.text.Length < 8)
        {
            errorMessage.text = "Password must be at least 8 characters long.";
            return false;
        }

        if (signingUp && username.text.Length == 0)
        {
            errorMessage.text = "Please enter a username.";
            return false;
        }

        if (signingUp && catname.text.Length == 0)
        {
            errorMessage.text = "Please enter a cat name.";
            return false;
        }

        return true;
    }
    
    public void SignUp()
    {
        clearError();
        signingUp = true;
        if (CheckInputs() == false) return;

        FirebaseAuth
        .DefaultInstance
        .CreateUserWithEmailAndPasswordAsync(email.text, password.text)
        .ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                // Handle the error
                Debug.Log(task.Exception);

                var firebaseException = task.Exception.GetBaseException() as FirebaseException;
                var errorCode = (AuthError)firebaseException.ErrorCode;

                switch (errorCode)
                {
                    case AuthError.MissingEmail:
                        errorMessage.text = "Please enter an email address.";
                        break;
                    case AuthError.MissingPassword:
                        errorMessage.text = "Please enter a password.";
                        break;
                    case AuthError.WrongPassword:
                        errorMessage.text = "Incorrect password.";
                        break;
                    case AuthError.InvalidEmail:
                        errorMessage.text = "Invalid email address.";
                        break;
                    case AuthError.EmailAlreadyInUse:
                        errorMessage.text = "Email address is already in use.";
                        break;
                    default:
                        errorMessage.text = "Unknown error occurred.";
                        break;
                    
                }
            }

            else if (task.IsCanceled)
            {
                Debug.LogError("Sign Up was cancelled");
                errorMessage.text = "Sign Up was cancelled";
            }

            else 
            {
                var authResult = task.Result;
                Debug.Log($"User created, new user ID is: {authResult.User.UserId}");

                 // creating the player profile in the database
                var player = new Player
                {
                    user = username.text,
                    cat = catname.text,
                    locations = 0
                };
                var json = JsonUtility.ToJson(player);

                FirebaseDatabase
                .DefaultInstance
                .GetReference("players")
                .Child(authResult.User.UserId)
                .SetRawJsonValueAsync(json); 
            }
        });

    }

    public void LogIn()
    {
        signingUp = false;
        clearError();
        if (CheckInputs() == false)
        {
            if (errorMessage.text == "Invalid email address.")
            {
                errorMessage.text = "Invalid email/password.";
            }
            return;
        }

            FirebaseAuth
            .DefaultInstance
            .SignInWithEmailAndPasswordAsync(loginEmail.text, loginPassword.text)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                {
                    // Handle the error
                    Debug.Log(task.Exception);
                    errorMessage.text = "Invalid email/password.";
                }

                else if (task.IsCanceled)
                {
                    Debug.LogError("Login was cancelled");
                    errorMessage.text = "Login was cancelled";
                }
                else 
                {
                    var authResult = task.Result;
                    Debug.Log($"User logged in, new user ID is: {authResult.User.UserId}");

                    // loading the player profile in the database
                    FirebaseDatabase
                        .DefaultInstance
                        .GetReference("players")
                        .Child(authResult.User.UserId)
                        .GetValueAsync().ContinueWithOnMainThread(task =>
                        {
                            if (task.IsFaulted)
                            {

                            }
                            else 
                            {
                                var json = task.Result.GetRawJsonValue();
                                var player = JsonUtility.FromJson<Player>(json);
                                if (player != null)
                                {
                                    Debug.Log($"Player name is: {player.user}, Cat name is: {player.cat}, Locations found: {player.locations}/5");
                                }
                            }
                        });
                }
            });
    }

    public void SignOut()
    {
        FirebaseAuth.DefaultInstance.SignOut();
        SceneManager.LoadScene("LogInSignUp");
        Debug.Log("User signed out");
        errorMessage.text = "User signed out";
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
}