using UnityEngine;
[CreateAssetMenu(menuName="Bedroom/Door encounter configuration")]
public sealed class DoorEncounterConfig : ScriptableObject
{
 public bool encounterEnabled=true;
 [HideInInspector] public float initialDelay=25;
 [Min(0)] public float footstepsDuration=5, approachSilence=.7f, gentleDuration=4, aggressiveDuration=5, silenceAfterBanging=1.1f, handleDuration=.5f, openingDuration=2, reactionGrace=.75f, listeningDuration=3, retreatDuration=3, attackDuration=.7f;
 public Vector2 cooldown=new Vector2(20,30);
 [Range(0,1),Tooltip("Chance the knocking stops and footsteps walk away without the door opening.")] public float fakeOutChance;
 [Tooltip("Signed degrees about the hinge's local Y: + swings out into the hallway, - into the bedroom (inward since T12).")] public float openingAngle=95;
 [Header("Door feel (hard ease-outs; times follow Ears_DoorOpen over handle + opening)")]
 [Min(.02f)] public float handleTurnSeconds=.12f; [Tooltip("Degrees of the handle's wiggle after it turns.")] public float handleWiggle=4;
 [Range(0,1),Tooltip("Share of handle + opening when the door jolts ajar (Ears_DoorOpen frame 13 of 60: the hand grabs the edge).")] public float crackAt=13f/60;
 public float crackAngle=8; [Min(.02f)] public float crackSeconds=.07f; [Tooltip("Degrees of tremble while it is held ajar.")] public float holdTremble=.4f;
 [Range(0,1),Tooltip("Share of handle + opening when the door is thrown open (Ears_DoorOpen frame 29 of 60).")] public float bangAt=29f/60;
 [Min(.02f)] public float throwSeconds=.18f; [Tooltip("Degrees past the stop; then two bounces.")] public float throwOvershoot=6; [Min(.02f)] public float bounceSeconds=.35f;
 [Range(0,1),Tooltip("Outside -> doorway: where the monster stands while its hand holds the door ajar.")] public float holdApproach=.3f;
 [Range(0,1),Tooltip("Share of the retreat when the door is slammed (the monster is out of the doorway by then).")] public float slamAt=.5f;
 [Min(.02f)] public float slamSeconds=.15f; [Tooltip("Degrees it kicks back open after the slam.")] public float slamRebound=2; [Min(.02f)] public float slamSettleSeconds=.25f;
 [Tooltip("Heavy thud when the door is thrown open (Story/Door_Bang).")] public AudioClip doorBang; [Range(0,1)] public float doorBangVolume=1;
 [Tooltip("The door slammed shut, played as it hits the frame (Story/Door_Slam). Empty: Door_Bang.")] public AudioClip doorSlam; [Range(0,1)] public float doorSlamVolume=1;
 public AudioClip distantFootsteps, approachingFootsteps, gentleKnocking, aggressiveKnocking, handleTurning, doorCreaking, monsterListening, retreating, attacking;
 public AudioClip doorClosing;
 [Header("Audio levels and pauses")]
 [Range(0,1)] public float approachStartVolume=.12f,approachEndVolume=.55f,retreatStartVolume=.5f;
 [Range(0,1)] public float gentleStartVolume=.18f,gentleEndVolume=.32f,aggressiveStartVolume=.42f,aggressiveEndVolume=.72f;
 [Min(0)] public float gentlePauseStart=.65f,gentlePauseEnd=.4f,aggressivePauseStart=.3f,aggressivePauseEnd=.1f;
 public bool loopFootsteps=false;
 public bool textCues=true, logResults=true;
}

