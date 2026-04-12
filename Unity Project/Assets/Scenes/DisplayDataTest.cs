using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using TMPro;
using System;
using System.Collections.Generic;

public class DisplayDataTest : MonoBehaviour
{
    public string url = "http://127.0.0.1:5000/test";

    public TextMeshProUGUI displayUI;

    void Start()
    {
        StartCoroutine(GetData());
    }

    IEnumerator GetData()
    {
        using UnityWebRequest webRequest = UnityWebRequest.Get(url);
        yield return webRequest.SendWebRequest();

        if (webRequest.result == UnityWebRequest.Result.Success)
        {
            string jsonResponse = webRequest.downloadHandler.text;

            OilRigData data = JsonUtility.FromJson<OilRigData>(jsonResponse);

            DisplayInGame(data);
        }
        else
        {
            Debug.LogError("Error: " + webRequest.error);
        }
    }

    void DisplayInGame(OilRigData data)
    {
        string displayString = "Oil Rig Data:\n";
        
        displayString += $"ID: {data.ID}\n";
        displayString += $"Name: {data.WellName}\n";
        displayString += $"Rig: {data.RigType}\n";
        displayString += $"Location: ({data.Latitude}, {data.Longitude})\n";

        displayUI.text = displayString;
    }
}

[Serializable]
public class OilRigData
{
    [SerializeField] public int ID;
    [SerializeField] public string WellName;
    [SerializeField] public string RigType;
    [SerializeField] public float Latitude;
    [SerializeField] public float Longitude;
}