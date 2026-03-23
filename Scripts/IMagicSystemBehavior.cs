using UnityEngine;


public struct MagicSystemData
{
    public float currentValue;
    public float maxValue;
}
public interface IMagicSystemBehavior
{
    // method to get the current magic skill of the player
    float GetCurrent();
    // method to get the maximum magic skill of the player
    float GetMax();
    // method to check whether there is enough magic available to spend
    bool CanConsume(float amount);
    // method to consume magic skill when casting a spell
    void Consume(float amount);
    // method to atomically spend magic and report whether it succeeded
    bool TryConsume(float amount);
    // method to regenerate magic skill over time
    void Regenerate(float amount);
}
