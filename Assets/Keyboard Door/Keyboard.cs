using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Keyboard : MonoBehaviour
{
    public string lockde;
    public string toch;
    public TMPro.TextMeshProUGUI password; // <-- اینجا تغییر کرد
    public AudioClip error;
    public AudioClip sucsessful;
    public AudioSource audio;
    public GameObject Object;
  
    void Update()
    {
        password.text = toch;
        if (toch.Length > 5)
        {
            toch = toch.Substring(0, 5);
        }
    }

    public void Word(string word)
    {
        toch += word;
    }

    public void delet()
    {
        toch = toch.Remove(toch.Length - 1, 1);
    }

    public void enter()
    {
        if (toch == lockde)
        {
            audio.PlayOneShot(sucsessful);
            Object.transform.position = new Vector3(-49.05212f, 5.096f, 89.50422f);
        }
        else
        {
            audio.PlayOneShot(error);
            toch = "";
        }
    }
}
