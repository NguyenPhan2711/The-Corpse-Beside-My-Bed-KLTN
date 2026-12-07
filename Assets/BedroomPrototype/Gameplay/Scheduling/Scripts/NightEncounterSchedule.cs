using UnityEngine;
public enum BedroomEncounterKind { None=-1, UnderBed=0, Door=1, Window=2, Corpse=3 }
[System.Serializable]
public struct DefensePair
{
    public BedroomEncounterKind first, second;
    public DefensePair(BedroomEncounterKind first,BedroomEncounterKind second){this.first=first;this.second=second;}
}
[CreateAssetMenu(menuName="Bedroom/Night encounter schedule")]
public sealed class NightEncounterSchedule : ScriptableObject
{
    [Tooltip("Real seconds from 12 AM to 6 AM (300 = 50 s per in-game hour). The clock starts when the night introduction is over.")]
    [Min(1)] public float nightSeconds = 300;
    [Min(0)] public float initialDelay = 18;
    [Tooltip("Seconds from one threat's start to the next chance for another. On nights with overlapping warnings this decides how soon a second cue can join the first.")]
    public Vector2 opportunityInterval = new Vector2(8,14);
    [Tooltip("Quiet seconds after the last active threat has ended before the next one can start (divided by the hourly ramp). 0,0 uses opportunityInterval.")]
    public Vector2 recoveryInterval;
    [Min(0)] public float underBedWeight=1, doorWeight=1, windowWeight=1;
    [Min(0)] public float corpseWeight;
    [Tooltip("Only honored on Night 1. None gives a genuinely random opening.")]
    public BedroomEncounterKind forceFirstEncounter = BedroomEncounterKind.None;
    [Tooltip("Every positive-weight threat appears once, in random order, before any repeats.")]
    public bool useShuffleBag;
    [Tooltip("If no threat left in the bag becomes eligible within this time, use weighted selection without consuming the bag.")]
    [Min(0)] public float shuffleBagFallbackSeconds=6;
    public bool allowOverlappingWarnings;
    [Range(1,4)] public int maximumWarningConcurrency=2;
    [Tooltip("A second threat reaching its defense stage starts its timer instead of waiting for the first defense to finish.")]
    public bool allowConcurrentDefense;
    [Tooltip("Extra reaction time given to a threat whose defense starts while another defense is running.")]
    [Min(0)] public float concurrentDefenseGrace=.75f;
    [Tooltip("With concurrent defense on, only these pairs may defend at the same time (order does not matter). Any other pair waits: the later threat holds before its defense stage, without its reaction timer running, until the earlier defense is resolved plus the director's quiet gap. Warnings still overlap. Defaults come from Play-mode tests of what a player can physically do at once.")]
    public DefensePair[] compatibleDefensePairs={new DefensePair(BedroomEncounterKind.Door,BedroomEncounterKind.Window),new DefensePair(BedroomEncounterKind.Door,BedroomEncounterKind.UnderBed)};
    [Header("Hourly ramp")]
    [Tooltip("x = night progress (0 = 12 AM, 1 = 6 AM), y = multiplier. Scheduling intervals are divided by this value.")]
    public AnimationCurve intervalRamp=new AnimationCurve(new Keyframe(0,1),new Keyframe(5f/6f,1.3f),new Keyframe(1,1.3f));
    [Header("Resources")]
    [Min(0)] public float flashlightRechargePerSecond=5;
    public float RampMultiplier(float progress)=>intervalRamp==null||intervalRamp.length==0?1:Mathf.Max(.1f,intervalRamp.Evaluate(Mathf.Clamp01(progress)));
    public bool DefensesCompatible(BedroomEncounterKind a,BedroomEncounterKind b)
    {
        if(compatibleDefensePairs==null)return false;
        foreach(var pair in compatibleDefensePairs)if((pair.first==a&&pair.second==b)||(pair.first==b&&pair.second==a))return true;
        return false;
    }
    public float Weight(BedroomEncounterKind kind) => kind==BedroomEncounterKind.UnderBed?underBedWeight:kind==BedroomEncounterKind.Door?doorWeight:kind==BedroomEncounterKind.Window?windowWeight:kind==BedroomEncounterKind.Corpse?corpseWeight:0;
}

