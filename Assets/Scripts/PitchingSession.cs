using UnityEngine;
using System.Collections;

/// <summary>
/// Automatically throws pitches in random sequence and tracks strikes vs balls
/// Attach to the same GameObject as BaseballLauncher
/// </summary>
public class PitchingSession : MonoBehaviour
{
    [Header("Pitching Settings")]
    [Tooltip("The baseball launcher component")]
    public BaseballLauncher launcher;

    [Tooltip("Delay between pitches (seconds)")]
    [Range(1f, 10f)]
    public float pitchDelay = 3f;

    [Tooltip("Auto-start pitching on Start")]
    public bool autoStart = true;

    [Tooltip("Maximum number of pitches (0 = unlimited)")]
    public int maxPitches = 0;

    [Header("Statistics")]
    [Tooltip("Total strikes")]
    public int strikes = 0;

    [Tooltip("Total balls")]
    public int balls = 0;

    [Tooltip("Total pitches thrown")]
    public int totalPitches = 0;

    [Header("Display")]
    [Tooltip("Show stats in console after each pitch")]
    public bool showStatsInConsole = true;

    [Tooltip("Show current pitch type")]
    public bool showPitchType = true;

    // Internal state
    private bool isPitching = false;
    private GameObject currentBall;
    private bool currentPitchCounted = false;
    private PitchType currentPitchType;

    void Start()
    {
        if (launcher == null)
        {
            launcher = GetComponent<BaseballLauncher>();
        }

        if (launcher == null)
        {
            Debug.LogError("PitchingSession: No BaseballLauncher found!");
            return;
        }

        if (autoStart)
        {
            StartPitching();
        }
    }

    /// <summary>
    /// Start the automatic pitching sequence
    /// </summary>
    public void StartPitching()
    {
        if (!isPitching)
        {
            isPitching = true;
            Debug.Log("<color=cyan>==== PITCHING SESSION STARTED ====</color>");
            StartCoroutine(PitchingSequence());
        }
    }

    /// <summary>
    /// Stop the automatic pitching sequence
    /// </summary>
    public void StopPitching()
    {
        isPitching = false;
        Debug.Log("<color=yellow>==== PITCHING SESSION STOPPED ====</color>");
        PrintFinalStats();
    }

    /// <summary>
    /// Reset all statistics
    /// </summary>
    public void ResetStats()
    {
        strikes = 0;
        balls = 0;
        totalPitches = 0;
        Debug.Log("<color=orange>Statistics reset!</color>");
    }

    IEnumerator PitchingSequence()
    {
        while (isPitching)
        {
            // Check if we've reached max pitches
            if (maxPitches > 0 && totalPitches >= maxPitches)
            {
                StopPitching();
                yield break;
            }

            // Select random pitch type
            PitchType[] pitchTypes = (PitchType[])System.Enum.GetValues(typeof(PitchType));
            currentPitchType = pitchTypes[Random.Range(0, pitchTypes.Length)];
            launcher.pitchType = currentPitchType;

            // Small delay to allow pitch type to update
            yield return new WaitForSeconds(0.1f);

            if (showPitchType)
            {
                Debug.Log($"<color=white>Pitch #{totalPitches + 1}: {currentPitchType}</color>");
            }

            // Launch the pitch
            launcher.LaunchBaseball();
            currentBall = launcher.LastSpawnedBall;
            currentPitchCounted = false;
            totalPitches++;

            // Wait for pitch to complete (either strike zone or timeout)
            float timeout = 5f;
            float elapsed = 0f;

            Debug.Log($"<color=white>⏱ Waiting for pitch result (timeout: {timeout}s)...</color>");

            while (elapsed < timeout && !currentPitchCounted)
            {
                elapsed += Time.deltaTime;

                // Check if ball still exists
                if (currentBall == null)
                {
                    Debug.LogWarning("<color=orange>⚠ Ball was destroyed or null</color>");
                    // Ball was destroyed, count as ball
                    if (!currentPitchCounted)
                    {
                        Debug.Log("<color=red>→ Counting as BALL (ball destroyed)</color>");
                        RecordBall();
                    }
                    break;
                }

                yield return null;
            }

            // If timeout reached and not counted, it's a ball
            if (!currentPitchCounted)
            {
                Debug.LogWarning($"<color=orange>⏱ TIMEOUT after {timeout}s - no strike zone detection</color>");
                Debug.Log("<color=red>→ Counting as BALL (timeout)</color>");
                RecordBall();
            }
            else
            {
                Debug.Log($"<color=lime>✓ Pitch counted in {elapsed:F2}s</color>");
            }

            // Wait before next pitch
            yield return new WaitForSeconds(pitchDelay);
        }
    }

    /// <summary>
    /// Called by StrikeZoneDetector when ball enters strike zone
    /// </summary>
    public void OnStrike(GameObject ball)
    {
        Debug.Log($"<color=cyan>PitchingSession.OnStrike() called with ball: {(ball != null ? ball.name : "NULL")}</color>");
        Debug.Log($"  Current ball: {(currentBall != null ? currentBall.name : "NULL")}");
        Debug.Log($"  Ball match: {ball == currentBall}, Already counted: {currentPitchCounted}");

        if (ball == currentBall)
        {
            if (!currentPitchCounted)
            {
                Debug.Log("<color=lime>→ Recording STRIKE</color>");
                RecordStrike();
            }
            else
            {
                Debug.LogWarning("<color=orange>⚠ Pitch already counted, ignoring</color>");
            }
        }
        else
        {
            Debug.LogWarning("<color=red>✗ Ball mismatch - not the current pitch ball</color>");
        }
    }

    /// <summary>
    /// Called by StrikeZoneDetector when ball misses strike zone
    /// </summary>
    public void OnBall(GameObject ball)
    {
        Debug.Log($"<color=cyan>PitchingSession.OnBall() called with ball: {(ball != null ? ball.name : "NULL")}</color>");
        
        if (ball == currentBall && !currentPitchCounted)
        {
            Debug.Log("<color=orange>→ Recording BALL</color>");
            RecordBall();
        }
    }

    void RecordStrike()
    {
        strikes++;
        currentPitchCounted = true;

        if (showStatsInConsole)
        {
            Debug.Log($"<color=green>✓ STRIKE!</color> | Strikes: {strikes} | Balls: {balls} | Total: {totalPitches} | Strike%: {GetStrikePercentage():F1}%");
        }
    }

    void RecordBall()
    {
        balls++;
        currentPitchCounted = true;

        if (showStatsInConsole)
        {
            Debug.Log($"<color=red>✗ BALL!</color> | Strikes: {strikes} | Balls: {balls} | Total: {totalPitches} | Strike%: {GetStrikePercentage():F1}%");
        }
    }

    float GetStrikePercentage()
    {
        if (totalPitches == 0) return 0f;
        return (strikes / (float)totalPitches) * 100f;
    }

    void PrintFinalStats()
    {
        Debug.Log($"\n<color=cyan>==== FINAL STATISTICS ====</color>\n" +
                  $"Total Pitches: {totalPitches}\n" +
                  $"Strikes: {strikes}\n" +
                  $"Balls: {balls}\n" +
                  $"Strike Percentage: {GetStrikePercentage():F1}%\n" +
                  $"<color=cyan>==========================</color>");
    }

    void OnGUI()
    {
        // Display stats on screen
        GUIStyle style = new GUIStyle();
        style.fontSize = 20;
        style.normal.textColor = Color.white;
        style.alignment = TextAnchor.UpperLeft;

        string statsText = $"Strikes: {strikes} | Balls: {balls} | Total: {totalPitches}\n" +
                          $"Strike%: {GetStrikePercentage():F1}%";

        GUI.Label(new Rect(10, 10, 500, 100), statsText, style);
    }
}
