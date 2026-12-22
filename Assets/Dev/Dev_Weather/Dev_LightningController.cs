using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Dev_LightningController : MonoBehaviour
{
    [Serializable]
    public class LightningPrefabEntry
    {
        public bool isEnabled = true;
        public string displayName = "Lightning Strike";
        public GameObject lightningPrefab;
        [Min(0)] public int strikeCount = 1;
        public Vector3 spawnPosition = Vector3.zero;
        public Vector3 spawnScale = Vector3.one;
        public bool useCustomDelayRange = false;
        [Min(0f)] public float minDelayBeforeNextStrike = 1f;
        [Min(0f)] public float maxDelayBeforeNextStrike = 2f;
    }

    [Header("Startup")]
    [SerializeField] private bool playOnStart = false;

    [Header("Global Timing")]
    [Min(0f)]
    [SerializeField] private float minTimeBetweenStrikes = 1f;

    [Min(0f)]
    [SerializeField] private float maxTimeBetweenStrikes = 3f;

    [Header("Lightning Prefabs")]
    [SerializeField] private List<LightningPrefabEntry> lightningPrefabs = new List<LightningPrefabEntry>();

    [Header("Optional Cleanup")]
    [SerializeField] private bool autoDestroySpawnedPrefabs = false;

    [Min(0f)]
    [SerializeField] private float destroyAfterSeconds = 3f;

    private Coroutine lightningSequenceCoroutine;
    private readonly List<GameObject> spawnedStrikes = new List<GameObject>();
    private bool paused;

    public bool IsSequenceRunning { get; private set; }
    public int SpawnedStrikeCount => spawnedStrikes.FindAll(strike => strike != null).Count;

    private void Start()
    {
        if (playOnStart)
            StartLightningSequence();
    }

    private void OnDisable()
    {
        StopSequenceInternal(false);
    }

    private void OnValidate()
    {
        if (maxTimeBetweenStrikes < minTimeBetweenStrikes)
            maxTimeBetweenStrikes = minTimeBetweenStrikes;

        if (lightningPrefabs == null)
            return;

        foreach (LightningPrefabEntry entry in lightningPrefabs)
        {
            if (entry == null)
                continue;

            if (entry.strikeCount < 0)
                entry.strikeCount = 0;

            if (entry.maxDelayBeforeNextStrike < entry.minDelayBeforeNextStrike)
                entry.maxDelayBeforeNextStrike = entry.minDelayBeforeNextStrike;
        }
    }

    // Starts the configured looping sequence until StopLightningSequence is called.
    public void StartLightningSequence()
    {
        if (IsSequenceRunning)
        {
            Debug.Log("LightningController: StartLightningSequence was called, but the sequence is already running.");
            return;
        }

        if (!HasPlayableEntries(true))
            return;

        lightningSequenceCoroutine = StartCoroutine(LightningSequenceRoutine(true));
    }

    public void StopLightningSequence()
    {
        StopSequenceInternal(true);
    }

    public void SetPaused(bool value)
    {
        if (paused == value) return;
        paused = value;
        foreach (GameObject strike in spawnedStrikes)
        {
            if (strike == null) continue;
            ParticleSystem[] effects = strike.GetComponentsInChildren<ParticleSystem>(true);
            foreach (ParticleSystem effect in effects)
            {
                if (paused) effect.Pause(true);
                else effect.Play(true);
            }
        }
    }

    public void ConfigureWeatherStrikes(GameObject strikePrefab)
    {
        if (IsSequenceRunning)
            StopLightningSequence();
        lightningPrefabs = new List<LightningPrefabEntry>();
        if (strikePrefab == null) return;
        lightningPrefabs.Add(new LightningPrefabEntry
        {
            isEnabled = true,
            displayName = strikePrefab.name,
            lightningPrefab = strikePrefab,
            strikeCount = 1,
            spawnPosition = strikePrefab.transform.position,
            spawnScale = strikePrefab.transform.localScale,
            useCustomDelayRange = true,
            minDelayBeforeNextStrike = 2f,
            maxDelayBeforeNextStrike = 4f,
        });
    }

    private IEnumerator LightningSequenceRoutine(bool loopSequence)
    {
        IsSequenceRunning = true;
        Debug.Log("LightningController: Lightning sequence started.");

        while (loopSequence && HasPlayableEntries(false))
            yield return PlayConfiguredPass(loopSequence);

        IsSequenceRunning = false;
        lightningSequenceCoroutine = null;
        Debug.Log("LightningController: Lightning sequence ended.");
    }

    // Walk through the enabled entries in inspector order and spawn each one by its configured count.
    private IEnumerator PlayConfiguredPass(bool waitAfterFinalStrike)
    {
        List<LightningPrefabEntry> playableEntries = GetPlayableEntries();
        int totalStrikesToSpawn = GetTotalStrikeCount(playableEntries);
        int strikesSpawned = 0;

        foreach (LightningPrefabEntry entry in playableEntries)
        {
            for (int i = 0; i < entry.strikeCount; i++)
            {
                SpawnStrike(entry);
                strikesSpawned++;

                bool shouldWaitForNextStrike = waitAfterFinalStrike || strikesSpawned < totalStrikesToSpawn;
                if (!shouldWaitForNextStrike)
                    continue;

                float delay = GetDelayBeforeNextStrike(entry);
                float elapsed = 0f;
                while (elapsed < delay)
                {
                    if (!paused) elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
        }
    }

    private void SpawnStrike(LightningPrefabEntry entry)
    {
        if (entry == null || entry.lightningPrefab == null)
            return;

        GameObject spawnedStrike = Instantiate(
            entry.lightningPrefab,
            entry.spawnPosition,
            entry.lightningPrefab.transform.rotation
        );

        spawnedStrike.transform.localScale = entry.spawnScale;
        spawnedStrikes.RemoveAll(strike => strike == null);
        spawnedStrikes.Add(spawnedStrike);

        Debug.Log(
            $"LightningController: Spawned '{GetEntryName(entry)}' at {entry.spawnPosition} with scale {entry.spawnScale}."
        );

        if (autoDestroySpawnedPrefabs)
            Destroy(spawnedStrike, destroyAfterSeconds);
    }

    private void StopSequenceInternal(bool logMessage)
    {
        bool wasRunning = IsSequenceRunning;

        if (lightningSequenceCoroutine != null)
        {
            StopCoroutine(lightningSequenceCoroutine);
            lightningSequenceCoroutine = null;
        }

        IsSequenceRunning = false;

        foreach (GameObject strike in spawnedStrikes)
            if (strike != null)
                Destroy(strike);
        spawnedStrikes.Clear();

        if (!logMessage)
            return;

        if (wasRunning)
            Debug.Log("LightningController: Lightning sequence stopped.");
        else
            Debug.Log("LightningController: StopLightningSequence was called, but no sequence was running.");
    }

    private bool HasPlayableEntries(bool logWarnings)
    {
        List<LightningPrefabEntry> playableEntries = GetPlayableEntries();
        if (playableEntries.Count > 0)
            return true;

        if (logWarnings)
            Debug.LogWarning("LightningController: No enabled lightning prefab entries with a prefab and strike count greater than zero were found.");

        return false;
    }

    private List<LightningPrefabEntry> GetPlayableEntries()
    {
        List<LightningPrefabEntry> playableEntries = new List<LightningPrefabEntry>();

        if (lightningPrefabs == null)
            return playableEntries;

        foreach (LightningPrefabEntry entry in lightningPrefabs)
        {
            if (entry == null)
                continue;

            if (!entry.isEnabled)
                continue;

            if (entry.lightningPrefab == null)
                continue;

            if (entry.strikeCount <= 0)
                continue;

            playableEntries.Add(entry);
        }

        return playableEntries;
    }

    private int GetTotalStrikeCount(List<LightningPrefabEntry> playableEntries)
    {
        int totalStrikes = 0;

        foreach (LightningPrefabEntry entry in playableEntries)
            totalStrikes += entry.strikeCount;

        return totalStrikes;
    }

    private float GetDelayBeforeNextStrike(LightningPrefabEntry entry)
    {
        float minDelay = minTimeBetweenStrikes;
        float maxDelay = maxTimeBetweenStrikes;

        if (entry.useCustomDelayRange)
        {
            minDelay = entry.minDelayBeforeNextStrike;
            maxDelay = entry.maxDelayBeforeNextStrike;
        }

        if (maxDelay < minDelay)
            maxDelay = minDelay;

        return UnityEngine.Random.Range(minDelay, maxDelay);
    }

    private string GetEntryName(LightningPrefabEntry entry)
    {
        if (!string.IsNullOrWhiteSpace(entry.displayName))
            return entry.displayName;

        if (entry.lightningPrefab != null)
            return entry.lightningPrefab.name;

        return "Lightning Strike";
    }
}
