using UnityEngine;
using System;
using UnityEngine.Networking;
using System.Collections;

public class LiveOceanData : MonoBehaviour
{

    void Start()
    {
        StartCoroutine(GetOceanConditions());
    }

    IEnumerator GetOceanConditions()
    {
        // URL that calls to the backend
        string url = "http://127.0.0.1:5000/getOceanConditions";
        using UnityWebRequest webRequest = UnityWebRequest.Get(url);
        yield return webRequest.SendWebRequest();

        // If request was successful
        if (webRequest.result == UnityWebRequest.Result.Success)
        {
            string jsonResponse = webRequest.downloadHandler.text;
            Debug.Log($"Received JSON: {jsonResponse}");

            // Print out the ocean conditions for now
            OceanConditions oceanConditions = JsonUtility.FromJson<OceanConditions>(jsonResponse);
            Debug.Log($"Station: {oceanConditions.station}, Temp: {oceanConditions.temperature}, Wind Speed: {oceanConditions.wind_speed}, Wind Direction: {oceanConditions.wind_direction}, Pressure: {oceanConditions.pressure}");
        }
        else
        {
            Debug.LogError($"Error: {webRequest.error}");
        }
    }

    [Serializable]
    public class OceanConditions
    {
        public string station;
        public float temperature;
        public float wind_speed;
        public float wind_direction;
        public float pressure;
    }


}
