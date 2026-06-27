using System.Text;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

// ============================================================================
// DATA MODELS (DTOs) FOR JSON SERIALIZATION
// ============================================================================

/// <summary>
/// Telemetry payload transmitted TO the Spring Boot backend.
/// </summary>
[System.Serializable]
public class StrategyRequest
{
    public int currentLap;
    public int tireAge;
    public bool safetyCarDeployed;
    public string tireCompound;
    public string weatherCondition;
    public double gapToCarBehind;
    public string projectedPitExitTraffic;
}

/// <summary>
/// Structured AI strategy response received FROM the Spring Boot backend.
/// </summary>
[System.Serializable]
public class StrategyResponse
{
    public string decision;
    public string reasoning;
    public string foundryCitation;
}

// ============================================================================
// MAIN UNITY COMPONENT
// ============================================================================

public class PitWallClient : MonoBehaviour
{
    [Header("Backend Configuration")]
    [Tooltip("The URL endpoint of your Spring Boot strategy controller.")]
    [SerializeField] private string backendUrl = "http://localhost:8080/api/strategy";

    [Header("Live Race Telemetry (Modifiable in Inspector)")]
    [Range(1, 100)] public int currentLap = 35;
    public int tireAge = 16;
    public bool safetyCarDeployed = true;
    
    [Tooltip("Options: Soft, Medium, Hard, Intermediate, Wet")]
    public string tireCompound = "Medium";
    
    [Tooltip("Options: Dry, Light Rain, Heavy Rain")]
    public string weatherCondition = "Dry";
    
    [Tooltip("Gap to the chasing car in seconds.")]
    public double gapToCarBehind = 1.2;
    
    [Tooltip("Options: Clean Air, DRS Train")]
    public string projectedPitExitTraffic = "Clean Air";

    /// <summary>
    /// Public trigger method. Hook this up to a Unity UI Button's OnClick() event.
    /// </summary>
    public void RequestPitStrategy()
    {
        // Dynamically capture values from the Inspector panel right when the button is pressed
        StrategyRequest payload = new StrategyRequest
        {
            currentLap = this.currentLap,
            tireAge = this.tireAge,
            safetyCarDeployed = this.safetyCarDeployed,
            tireCompound = this.tireCompound,
            weatherCondition = this.weatherCondition,
            gapToCarBehind = this.gapToCarBehind,
            projectedPitExitTraffic = this.projectedPitExitTraffic
        };

        StartCoroutine(SendStrategyRequest(payload));
    }

    /// <summary>
    /// Coroutine handling the asynchronous REST API call via raw JSON bytes.
    /// </summary>
    private IEnumerator SendStrategyRequest(StrategyRequest requestData)
    {
        // 1. Serialize the C# data model into a raw JSON string
        string jsonData = JsonUtility.ToJson(requestData);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);

        // 2. Build the HTTP request object
        using (UnityWebRequest request = new UnityWebRequest(backendUrl, "POST"))
        {
            // Attach raw byte upload handler and string download buffer
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            
            // Explicitly pass content headers so Spring Boot parses it via Jackson ObjectMapper
            request.SetRequestHeader("Content-Type", "application/json");

            Debug.Log("<color=lime>[PitWall Client]</color> Transmitting telemetry payload to local server...");

            // 3. Yield execution back to the game engine until network completes
            yield return request.SendWebRequest();

            // 4. Handle connection or API protocol failure states
            if (request.result == UnityWebRequest.Result.ConnectionError || 
                request.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError($"<color=red>[PitWall Error]</color> Transmission failed: {request.error}");
            }
            else
            {
                // 5. Success path: Parse response string back to structured C# object
                string jsonResponse = request.downloadHandler.text;
                StrategyResponse responseData = JsonUtility.FromJson<StrategyResponse>(jsonResponse);

                // 6. Output formatted responses into the Unity console
                Debug.Log($"<color=cyan><b>[DECISION]:</b></color> {responseData.decision}");
                Debug.Log($"<color=yellow><b>[REASONING]:</b></color> {responseData.reasoning}");
                Debug.Log($"<color=silver><b>[TELEMETRY REF]:</b></color> {responseData.foundryCitation}");
            }
        }
    }
}