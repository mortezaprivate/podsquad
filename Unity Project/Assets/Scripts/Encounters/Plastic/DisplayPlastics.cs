using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using TMPro;
using System.Collections.Generic;

public class DisplayPlastics : MonoBehaviour
{
    public string url = "http://127.0.0.1:5000/getPlasticData";
    public TextMeshProUGUI displayUI;

    void Start()
    {
        StartCoroutine(GetPlasticData());        
    }

    IEnumerator GetPlasticData()
    {
        using UnityWebRequest webRequest = UnityWebRequest.Get(url);
        yield return webRequest.SendWebRequest();

        if (webRequest.result == UnityWebRequest.Result.Success)
        {
            string jsonResponse = webRequest.downloadHandler.text;

            PlasticWrapper wrapper = JsonUtility.FromJson<PlasticWrapper>(jsonResponse);
            DisplayInGame(wrapper.items[0]);
        }
        else
        {
            Debug.LogError($"Error: {webRequest.error}");
        }
    }

    void DisplayInGame(PlasticItem item)
    {
        string details = "No details";
        if (item.PlasticData != null && item.PlasticData.Count > 0)
        {
            details = $"Color: {item.PlasticData[0].Colour}, Type: {item.PlasticData[0].Type}";
        }

        string displayText = $"ID: {item.ID}\n" +
                             $"Start Latitude: {item.StartLatitude}\n" +
                             $"Length of first item: {item.PlasticData[0].Length}\n" +
                             $"{details}";
        
        displayUI.text = displayText;
    }
}

public class PlasticItem
{
    public int ID;
    public float StartLatitude;
    public float EndLatitude;
    public float StartLongitude;
    public float EndLongitude;
    
    public List<PlasticDetail> PlasticData; 
}

public class PlasticDetail
{
    public string Colour;
    public float Length;
    public string PolymerType;
    public string Type;
}

public class PlasticWrapper
{
    public List<PlasticItem> items;
}