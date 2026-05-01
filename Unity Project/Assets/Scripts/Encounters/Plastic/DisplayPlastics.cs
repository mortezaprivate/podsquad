using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using TMPro;
using System.Collections.Generic;
using System;

public class DisplayPlastics : MonoBehaviour
{
    public string baseURL = "http://127.0.0.1:5000/getPlasticData";

    [Header("Filter Bounds Sent To Backend")]
    public float minLatitude;
    public float maxLatitude;
    public float minLongitude;
    public float maxLongitude;

    [Header("Shape Prefabs")]
    public GameObject softPlasticPrefab;
    public GameObject hardPlasticPrefab;
    public GameObject styrofoamPrefab;
    public GameObject linePrefab;
    public GameObject pelletPrefab;

    [Header("Coordinate Scaler")]
    public float coordinateScaler = 1;

    [Header("Map Origin")]
    public float originLat = -39.31105f;
    public float originLon = 163.59665f;


    void Start()
    {
        StartCoroutine(GetPlasticData());        
    }

    IEnumerator GetPlasticData()
    {
        // URL that calls to the backend
        string url = $"{baseURL}?maxLat={maxLatitude}&minLat={minLatitude}&maxLon={maxLongitude}&minLon={minLongitude}";
        using UnityWebRequest webRequest = UnityWebRequest.Get(url);
        yield return webRequest.SendWebRequest();

        // If request was successful
        if (webRequest.result == UnityWebRequest.Result.Success)
        {
            string jsonResponse = webRequest.downloadHandler.text;
            Debug.Log($"Received JSON: {jsonResponse}");

            // Spawn shapes based on data
            PlasticWrapper wrapper = JsonUtility.FromJson<PlasticWrapper>(jsonResponse);
            SpawnShapes(wrapper);
        }
        else
        {
            Debug.LogError($"Error: {webRequest.error}");
        }
    }

    void SpawnShapes(PlasticWrapper wrapper)
    {
        // Iterate through each plastic item
        foreach (PlasticItem item in wrapper.items)
        {
            // Item has no data
            if (item.PlasticData == null || item.PlasticData.Count == 0)
            {
                Debug.LogWarning($"PlasticItem with ID {item.ID} has no PlasticData.");
                continue;
            }

            // Spawns plastic at the specific coordinate depending on the lat and long
            Debug.Log($"Spawning plastic with ID {item.ID} at coordinates ({item.StartLatitude}, {item.StartLongitude}) to ({item.EndLatitude}, {item.EndLongitude})");
            float latDiff = item.StartLatitude - originLat;
            float lonDiff = item.StartLongitude - originLon;
            Vector3 spawn = new Vector3(lonDiff * coordinateScaler, 0, latDiff * coordinateScaler);

            // Determines the type of plastic and the corresponding prefab
            GameObject prefab;
            string plasticType = item.PlasticData[0].Type.ToLower();

            switch (plasticType)
            {
                case "soft":
                    prefab = softPlasticPrefab;
                    break;
                case "hard":
                    prefab = hardPlasticPrefab;
                    break;
                case "styrofoam":
                    prefab = styrofoamPrefab;
                    break;
                case "line":
                    prefab = linePrefab;
                    break;
                case "pellet":
                    prefab = pelletPrefab;
                    break;
                default:
                    Debug.LogWarning($"Unknown plastic type '{plasticType}' for item ID {item.ID}. Using soft plastic prefab as default.");
                    prefab = softPlasticPrefab;
                    break;
            }

            GameObject spawnedObject = Instantiate(prefab, spawn, Quaternion.identity);

            spawnedObject.tag = "Plastic";

            // Sets the colour and scale depending on the data from the backend
            Color color = getColorFromString(item.PlasticData[0].Colour);

            Renderer renderer = spawnedObject.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = color;
            }
            float plasticLength = item.PlasticData[0].Length;
            float newScale = plasticLength / 10f; 
            spawnedObject.transform.localScale = new Vector3(newScale, newScale, newScale);

            spawnedObject.name = $"Plastic_{item.ID}_{plasticType}";
        }
    }


    // Helper to get unity colour from string
    private Color getColorFromString(string color)
    {
        if (string.IsNullOrEmpty(color))
            return Color.grey;

        color = color.ToLower();
        return color switch
        {
            "orange" => Color.red,
            "purple" => Color.blue,
            "red" => Color.red,
            "yellow" => Color.yellow,
            "green" => Color.green,
            "brown" => Color.brown,
            "black" => Color.black,
            "blue" => Color.blue,
            "white/transparent" => new Color(1f, 1f, 1f, 0.5f),
            _ => Color.grey
        };
    }
}

[Serializable]
public class PlasticItem
{
    public int ID;
    public float StartLatitude;
    public float EndLatitude;
    public float StartLongitude;
    public float EndLongitude;
    
    public List<PlasticDetail> PlasticData; 
}

[Serializable]
public class PlasticDetail
{
    public string Colour;
    public float Length;
    public string PolymerType;
    public string Type;
}

[Serializable]
public class PlasticWrapper
{
    public List<PlasticItem> items;
}