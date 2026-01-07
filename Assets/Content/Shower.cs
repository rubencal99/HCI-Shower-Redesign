using UnityEngine;
using TMPro;  // Or TMPro if you use TextMeshPro
using System.Collections;
using System.Xml;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using static UnityEngine.InputSystem.InputControlScheme.MatchResult;

public class Shower : MonoBehaviour
{
    // Possible states for the shower
    public enum ShowerState
    {
        Off,
        On,
        Help
    }

    [Header("UI References")]
    // Assign this in the Inspector to a Text or TextMeshProUGUI for status updates
    public TextMeshProUGUI temperatureReading;
    public TextMeshProUGUI timeReading;
    public TextMeshProUGUI statusText;
    public TextMeshProUGUI onText;
    [Range(0f, 10f)] public float speed = 2f;  // How fast to oscillate
    bool helpTimer = false;

    // If you use TextMeshPro, use: public TMPro.TextMeshProUGUI statusText;

    [Header("Shower Handle / Temperature Settings")]
    // The handle transform whose Y-rotation controls temperature
    public Transform handle;
    // Range of local Y-rotation (in degrees) for the handle
    public float minX = -4.675f;
    public float maxX = -5.885f;
    // Range of possible temperatures
    public float minTemperature = 50f;
    public float maxTemperature = 120f;
    public float currentTemperature = 90f;
    public float showerTime = 0f;

    float tempRange;
    float positionRange;

    [Header("Audio")]
    // Assign an AudioSource in the Inspector with your "water running" clip
    public AudioSource waterSound;

    // Internal state
    private ShowerState currentState = ShowerState.Off;

    public AudioDetection AudioDetection;
    // This pattern looks for "increase" or "decrease" at the start,
    // optional text, then optionally "by <number>".
    // The optional number is captured as the named group 'amount'.
    Regex temperatureRegex = new Regex(@"^(?<cmd>increase|decrease)\s*(?:.*?\bby\b\s*(?<amount>\d+))?", RegexOptions.IgnoreCase);

    private void Start()
    {
        // Make sure initial status text matches the default state
        UpdateShowerDisplay(currentTemperature);
        StartCoroutine(FadeLoop());

        tempRange = maxTemperature - minTemperature;
        positionRange = maxX - minX;
    }

    private void Update()
    {
        // 1. Simulate "voice commands" via key presses
        if (Input.GetKeyDown(KeyCode.O)) // e.g., "O" for "On"
        {
            SetShowerState(ShowerState.On);
            //AudioDetection.StartListening();
        }
        else if (Input.GetKeyDown(KeyCode.F)) // e.g., "F" for "Off"
        {
            SetShowerState(ShowerState.Off);
            //AudioDetection.StopListening();
            showerTime = 0f;
        }
        else if (Input.GetKeyDown(KeyCode.H) && currentState == ShowerState.On)
        {
            SetShowerState(ShowerState.Help);
        }

        // Constrain the handle’s rotation
        //ConstrainHandleRotation();
        float currentTemp = CalculateTemperatureFromHandle();
        UpdateShowerDisplay(currentTemp);
    }

    /// <summary>
    /// Changes the shower state and handles audio playback.
    /// </summary>
    public void SetShowerState(ShowerState newState)
    {

        currentState = newState;
        if (currentState == ShowerState.On || currentState == ShowerState.Help)
        {
            // Start water sound if not already playing
            if (waterSound && !waterSound.isPlaying)
            {
                waterSound.Play();
            }
            showerTime += Time.deltaTime;
            CheckTemp();
        }
        else
        {
            // Stop water sound
            if (waterSound && waterSound.isPlaying)
            {
                waterSound.Stop();
            }
            showerTime = 0;
            RemoveInfo();
        }
    }

    public void FlipShowerState()
    {
        if(currentState == ShowerState.Off)
        {
            SetShowerState(ShowerState.On);
        }
        else
        {
            SetShowerState(ShowerState.Off);
        }
    }

    /// <summary>
    /// Clamps the handle's local Y rotation to the specified range.
    /// </summary>
    private void ConstrainHandlePosition()
    {
        if (handle == null) return;

        // Read local rotation
        Vector3 angles = handle.localEulerAngles;

        // Because Unity returns eulerAngles in [0..360], convert to [-180..180] range for easier clamping
        float y = angles.y;
        if (y > 180f) y -= 360f;

        // Clamp Y
        y = Mathf.Clamp(y, maxX, minX);

        // Convert back to [0..360] if needed
        if (y < 0f) y += 360f;

        // Reassign localEulerAngles
        angles.y = y;
        handle.localEulerAngles = angles;
    }

    /// <summary>
    /// Calculates temperature from the handle's local X position.
    /// Maps [minX..maxX] -> [minTemperature..maxTemperature].
    /// </summary>
    private float CalculateTemperatureFromHandle()
    {
        if (handle == null)
            return minTemperature; // Fallback if handle is missing

        float xPos = handle.localPosition.x;

        // Convert X to a 0..1 fraction across the [minX..maxX] range
        float t = Mathf.InverseLerp(minX, maxX, xPos);

        // Map that fraction to [minTemperature..maxTemperature]
        float temp = Mathf.Lerp(minTemperature, maxTemperature, t);
        return temp;
    }

    /// <summary>
    /// Moves the handle's local X position based on a temperature delta from voice commands.
    /// </summary>
    private void MoveHandle(int amount)
    {
        // First, clamp to the valid temperature range
        float newTemperature = Mathf.Clamp(currentTemperature + amount, minTemperature, maxTemperature);
        // Convert that to a 0..1 fraction
        float fraction = (newTemperature - minTemperature) / (maxTemperature - minTemperature);
        // Translate fraction into a local X position along [minX..maxX]
        float newX = Mathf.Lerp(minX, maxX, fraction);

        Vector3 pos = handle.localPosition;
        pos.x = newX;
        handle.localPosition = pos;
    }

    /// <summary>
    /// Updates the status text when the shower is ON and we have a temperature.
    /// </summary>
    private void UpdateShowerDisplay(float temperature)
    {
        if (!statusText) return;
        currentTemperature = temperature;
        switch (currentState)
        {
            case ShowerState.Off:
                statusText.fontSize = 30;
                statusText.text = "Say \n\"Shower On\" \nto Start";
                onText.text = "ON";
                break;
            case ShowerState.On:
                // Display the current temperature
                showerTime += Time.deltaTime;
                temperatureReading.text = $"{currentTemperature:F1}°F";
                timeReading.text = ((int)showerTime).ToString() + " s";
                statusText.fontSize = 30;
                onText.text = "OFF";
                if (helpTimer)
                    statusText.text = "\n\"Help\" \nfor more";
                else
                    statusText.text = "\n\"Shower Off\" \nto Stop";
                break;
            case ShowerState.Help:
                showerTime += Time.deltaTime;
                temperatureReading.text = "";
                statusText.fontSize = 15;
                statusText.text = "Help Menu\n\"Increase Temperature\"\n\"Decrease Temperature\"\n\"Time Check\"\n\"Back\"";
                break;
        }
    }

    public void InterpretUserSpeech(string transcribedText)
    {
        // Sanitize input (remove extra spacing, set to lower, etc.)
        string text = transcribedText.Trim().ToLower();

        // 1) Check direct commands first
        if (Regex.IsMatch(text, @"\bshower on\b"))
        {
            SetShowerState(ShowerState.On);
            return;
        }
        if (Regex.IsMatch(text, @"\bshower off\b"))
        {
            SetShowerState(ShowerState.Off);
            return;
        }
        if (currentState == ShowerState.On)
        {
            if (Regex.IsMatch(text, @"\bhelp\b"))
                {
                SetShowerState(ShowerState.Help);
                return;
            }
            else if (Regex.IsMatch(text, @"\btime check\b"))
            {
                SetShowerState(ShowerState.On);
                CheckTime();
                return;
            }
            System.Text.RegularExpressions.Match match = temperatureRegex.Match(text);
            if(match.Success)
            {
                // cmd will be "increase" or "decrease"
                string cmd = match.Groups["cmd"].Value.ToLower();

                // amount is the numeric string (if present), e.g. "5"
                string amtStr = match.Groups["amount"].Value;

                // Default to 1 if no number was specified
                int amount = 1;
                if (!string.IsNullOrEmpty(amtStr))
                {
                    int.TryParse(amtStr, out amount);
                }

                // Now use cmd and amount as needed
                if (cmd == "increase")
                    AdjustTemperature(amount);
                else
                    AdjustTemperature(amount * -1);
            }
        }
        if (currentState == ShowerState.Help)
        {
            if (Regex.IsMatch(text, @"\bback\b"))
            {
                SetShowerState(ShowerState.On);
                return;
            }
            else if (Regex.IsMatch(text, @"\btime check\b"))
            {
                SetShowerState(ShowerState.On);
                CheckTime();
                return;
            }
        }
    }

    public void AdjustTemperature(int amount)
    {
        MoveHandle(amount);
    }

    public void RemoveInfo()
    {
        Color color = timeReading.color;
        color.a = 0;
        timeReading.color = color;
        temperatureReading.color = color;
    }

    public void CheckTemp()
    {
        Color color = timeReading.color;
        color.a = 0;
        timeReading.color = color;
        color.a = 1;
        temperatureReading.color = color;
    }

    public void CheckTime()
    {
        Color color = timeReading.color;
        color.a = 1;
        timeReading.color = color;
        color.a = 0;
        temperatureReading.color = color;
    }
    private IEnumerator FadeLoop()
    {
        while (true)
        {
            // 1. Fade in from alpha = 0 to alpha = 1
            for (float t = 0f; t < speed; t += Time.deltaTime)
            {
                float alpha = t / speed; // 0..1
                SetTextAlpha(alpha);
                yield return null;
            }
            SetTextAlpha(1f);

            // Optional pause fully opaque
            yield return new WaitForSeconds(0.5f);

            // 2. Fade out from alpha = 1 to alpha = 0
            for (float t = 0f; t < speed; t += Time.deltaTime)
            {
                float alpha = 1f - (t / speed); // 1..0
                SetTextAlpha(alpha);
                yield return null;
            }
            SetTextAlpha(0f);
            helpTimer = !helpTimer;
            // Optional pause fully transparent
            yield return new WaitForSeconds(0.5f);
        }
    }

    private void SetTextAlpha(float alpha)
    {
        if (!statusText) return;
        Color c1 = statusText.color;
        Color c2 = onText.color;
        c1.a = alpha;
        c2.a = alpha;
        statusText.color = c1;
        onText.color = c2;
    }

}