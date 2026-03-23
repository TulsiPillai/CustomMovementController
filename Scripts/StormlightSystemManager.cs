using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StormlightSystemManager : MonoBehaviour, IMagicSystemBehavior
{
    [SerializeField] private float lashingActivationThreshold = 1f;
    [SerializeField] private float regenerationPerSecond = 5f;
    [SerializeField] private float regenerationDelay = 0.5f;
    [SerializeField] private TextMeshProUGUI stormlightText; // Reference to the TextMeshPro component for displaying stormlight
    [SerializeField] private Image stormlightProgressBar; // Reference to the Image component for the stormlight progress bar

    public float currentStormlight;
    public float maxStormlight;
    public bool lashingActive { get; private set; }
    private float lastConsumeTime;

    private void Start()
    {
        currentStormlight = maxStormlight; // Initialize current stormlight to max at the start
        lastConsumeTime = Time.time;
        UpdateStormlightUI();
    }

    public float GetCurrent()
    {
        return currentStormlight;
    }

    public float GetMax()
    {
        return maxStormlight;
    }

    public bool CanConsume(float amount)
    {
        return currentStormlight >= amount;
    }

    public void Consume(float amount)
    {
        currentStormlight -= amount;
        if (currentStormlight < 0)
        {
            currentStormlight = 0; // Ensure stormlight doesn't go below zero
        }

        lastConsumeTime = Time.time;
        UpdateStormlightUI();
    }

    public bool TryConsume(float amount)
    {
        if (!CanConsume(amount))
        {
            return false;
        }

        Consume(amount);
        return true;
    }

    public void Regenerate(float amount)
    {
        currentStormlight += amount;
        if (currentStormlight > maxStormlight)
        {
            currentStormlight = maxStormlight; // Ensure stormlight doesn't exceed max
        }
        UpdateStormlightUI();
    }

    private void UpdateStormlightUI()
    {
        if (stormlightText != null)
        {
            stormlightText.text = $"{Mathf.Round(currentStormlight)}/{maxStormlight}";
        }

        if (stormlightProgressBar != null)
        {
            float fillValue = maxStormlight > 0f ? currentStormlight / maxStormlight : 0f;
            stormlightProgressBar.fillAmount = Mathf.Clamp01(fillValue);
        }
    }

    void Update()
    {
        if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.W))
        {
            if (CanConsume(lashingActivationThreshold))
            {
                lashingActive = true;
            }
        }
        else
        {
            lashingActive = false;
        }

        bool canRegenerate = currentStormlight < maxStormlight
            && !lashingActive
            && Time.time >= lastConsumeTime + regenerationDelay;

        if (canRegenerate)
        {
            Regenerate(regenerationPerSecond * Time.deltaTime);
        }
    }
}
