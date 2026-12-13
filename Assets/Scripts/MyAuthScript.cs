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
    public TMP_InputField email;
    public TMP_InputField password;
    public TMP_Text errorMessage;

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
            SceneManager.LoadScene("CoolGame");
        }
        else
        {
            Debug.Log("User is not logged in");
        }
    }

    private bool CheckInputs()
    {
         // Clear error msg
        errorMessage.text = "";

        // check for empty inputs
        if (email.text.Length == 0)
        {
            errorMessage.text = "Please enter an email address";
            return false;
        }

        else if (password.text.Length == 0)
        {
            errorMessage.text = "Please enter a password.";
            return false;
        }

        else if (password.text.Length < 8)
        {
            errorMessage.text = "Password must be at least 8 characters long.";
            return false;
        }

        return true;
    }
    
    public void SignUp()
    {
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
                var player = new Player("Bob", "Mage", transform.position);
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
       if (CheckInputs() == false) return;

        FirebaseAuth
        .DefaultInstance
        .SignInWithEmailAndPasswordAsync(email.text, password.text)
        .ContinueWithOnMainThread(task =>
        {
             if (task.IsFaulted)
            {
                // Handle the error
                Debug.Log(task.Exception);
                errorMessage.text = task.Exception.Message;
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
                            Debug.Log($"Player name is: {player.name}");
                        }
                    });
            }
        });
    }

    public void ForgotPassword()
    {
        errorMessage.text = "";
        // check that user has entered an email
        if(email.text.Length == 0)
        {
            errorMessage.text = "Please enter an email address";
            return;
        }
        FirebaseAuth.DefaultInstance
            .SendPasswordResetEmailAsync(email.text)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                {
                    // Handle the error
                    Debug.LogError(task.Exception);
                    errorMessage.text = task.Exception.Message;
                }
                else if (task.IsCanceled)
                {
                    Debug.LogError("Forgot password was cancelled");
                    errorMessage.text = "Forgot password was cancelled";
                }
                else
                {
                    // Successfully sent password reset email
                    errorMessage.text = "Please check your email for steps to reset your password";
                }
        });
    }

    public void SignOut()
    {
        FirebaseAuth.DefaultInstance.SignOut();
        SceneManager.LoadScene("SampleScene");
        Debug.Log("User signed out");
    }
}