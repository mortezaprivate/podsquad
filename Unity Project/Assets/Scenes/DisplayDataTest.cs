using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using TMPro;
using System;
using System.Collections.Generic;


/// <summary>
/// Main class to obtain data from API and display it in game.
/// </summary>
public class DisplayDataTest : MonoBehaviour
{
    // API endpoint URL
    public string url = "http://127.0.0.1:5000/test";

    public TextMeshProUGUI displayUI;

    void Start()
    {
        StartCoroutine(GetData());
    }

    /// <summary>
    /// Asynchronous method to fetch data from API.
    /// </summary>
    /// <returns>
    /// Data displayed in game if sucessful, error message otherwise.
    /// </returns>
    IEnumerator GetData()
    {
        // Create request from API
        using UnityWebRequest webRequest = UnityWebRequest.Get(url);

        // Pause while waiting for response
        yield return webRequest.SendWebRequest();

        // Successful request
        if (webRequest.result == UnityWebRequest.Result.Success)
        {
            string jsonResponse = webRequest.downloadHandler.text;
            OilRigData data = JsonUtility.FromJson<OilRigData>(jsonResponse);
            DisplayInGame(data);
        }
        // Failed request
        else
        {
            Debug.LogError("Error: " + webRequest.error);
        }
    }

    /// <summary>
    /// Method to display data in game
    /// </summary>
    /// <param name="data">The oil rig data to display.</param>
    void DisplayInGame(OilRigData data)
    {
        // Display data in game
        string displayString = "Oil Rig Data:\n";
        
        displayString += $"ID: {data.ID}\n";
        displayString += $"Name: {data.WellName}\n";
        displayString += $"Rig: {data.RigType}\n";
        displayString += $"Location: ({data.Latitude}, {data.Longitude})\n";

        displayUI.text = displayString;
    }
}


/// <summary>
/// Class to represent the oil rig data structure obtained from the API.
/// </summary>
/// <remarks>
/// The fields in this class need to match the keys in the JSON response from the API.
/// </remarks>
[Serializable]
public class OilRigData
{
    public int ID;
    public string WellName;
    public string RigType;
    public float Latitude;
    public float Longitude;
}