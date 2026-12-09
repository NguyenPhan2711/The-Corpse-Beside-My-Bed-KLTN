using System;
using System.Collections;
using UnityEngine;
public sealed class BedroomWindowPanel : MonoBehaviour
{
 public BedroomPhaseController phases;public BedroomEncounterDirector director;public Transform hinge,latch;
 public float openingAngle=-95;
 [Header("Thrown open by the monster")][Min(.05f)] public float throwSeconds=.2f;[Tooltip("Degrees past the stop at the end of the throw.")] public float throwOvershoot=6;[Min(.05f)] public float throwBounceSeconds=.3f;
 [Header("Slammed shut by the player")][Min(.05f)] public float slamSeconds=.15f;[Tooltip("Degrees it kicks back open after hitting the frame.")] public float slamRebound=2;[Min(.05f)] public float slamSettleSeconds=.2f;
 [Tooltip("Plays when the slam has settled (UI_Toggle).")] public AudioClip latchClick;[Range(0,1)] public float latchClickVolume=.5f;
 public AudioSource closingSource;[Tooltip("Optional close sound from the night's window config, at Closing Audio Normalized Time.")] public AudioClip closingClip;
 [Range(0,1),Tooltip("0 starts with closing motion; 1 plays at the final latch.")] public float closingAudioNormalizedTime=0;
 public bool IsWindowOpen {get;private set;}public bool IsAnimating {get;private set;}public float OpenSeconds {get;private set;}public float OpenAmount {get;private set;}
 public bool HeadOccupiesOpening {get;set;}
 public event Action Closed;
 // Whole manual close: the slam and the rebound; the latch clicks at the end.
 public float CloseDuration=>slamSeconds+slamSettleSeconds;
 public bool IsThrowing=>throwTime>=0;
 public int LatchClicks {get;private set;}
 Quaternion closedRotation=Quaternion.identity,latchRest=Quaternion.identity;Coroutine closing;float throwTime=-1;AudioSource clickSource;
 void Awake(){closedRotation=hinge.localRotation;latchRest=latch.localRotation;SetOpenAmount(0);clickSource=GameAudio.NewSource(latch?latch.gameObject:gameObject);clickSource.spatialBlend=1;clickSource.minDistance=1;}
 void OnEnable(){if(phases)phases.PhaseChanged+=PhaseChanged;}
 void OnDisable(){if(phases)phases.PhaseChanged-=PhaseChanged;if(Application.isPlaying)ResetClosed();}
 void PhaseChanged(BedroomPhase state){if(state!=BedroomPhase.NightGameplay)ResetClosed();}
 void Update()
 {
  if(IsWindowOpen&&phases.State==BedroomPhase.NightGameplay)OpenSeconds+=Time.deltaTime;
  if(throwTime<0||GamePause.IsPaused)return;
  throwTime+=Time.deltaTime;float full=Mathf.Abs(openingAngle);
  if(throwTime<throwSeconds){float degrees=(full+throwOvershoot)*Snap.ExpoOut(throwTime/throwSeconds);Pose(Mathf.Min(1,degrees/Mathf.Max(.01f,full)),Mathf.Max(0,degrees-full));}
  else if(throwTime<throwSeconds+throwBounceSeconds)Pose(1,Snap.Bounce(throwTime-throwSeconds,throwBounceSeconds,throwOvershoot,2));
  else{throwTime=-1;Pose(1,0);}
 }
 // Linear in the angle (the hard motions shape it themselves). Cancels a throw in progress.
 public void SetOpenAmount(float amount){throwTime=-1;Pose(amount,0);}
 // extraDegrees: past the stop (+) or back from it (-), in the opening direction.
 void Pose(float amount,float extraDegrees){OpenAmount=Mathf.Clamp01(amount);if(hinge)hinge.localRotation=closedRotation*Quaternion.Euler(0,openingAngle*OpenAmount+Mathf.Sign(openingAngle)*extraDegrees,0);IsWindowOpen=OpenAmount>=.999f;}
 // Thrown open by the monster: to the stop in throwSeconds (expo-out), past it by throwOvershoot, then two bounces. Open as soon as it reaches the stop.
 public void Throw(){ResetLatch();throwTime=0;}
 public void Rattle(float time,float strength){latch.localRotation=latchRest*Quaternion.Euler(0,0,Mathf.Sin(time*55)*strength*9);}
 public void ResetLatch(){if(latch)latch.localRotation=latchRest;}
 public string CloseBlockedReason
 {
  get
  {
   if(phases.State!=BedroomPhase.NightGameplay)return GameText.UI("reason.nightInactive");
   if(phases.IsTransitioning)return GameText.UI("reason.transition");
   if(phases.PlayerState!=NightPlayerState.OutOfBed)return GameText.UI("reason.getOutFirst");
   if(HeadOccupiesOpening)return GameText.UI("reason.windowOccupied");
   if(IsAnimating)return GameText.UI("reason.windowClosing");
   if(!IsWindowOpen)return GameText.UI("reason.windowAlreadyClosed");
   return director.OperationBlockedReason(this);
  }
 }
 public bool TryClose(){if(!Application.isPlaying||CloseBlockedReason.Length!=0||!director.TryAcquireOperation(this))return false;closing=StartCoroutine(CloseRoutine());return true;}
 // A hard slam (accelerating into the frame), a small kick back open, settle, then the latch clicks.
 IEnumerator CloseRoutine()
 {
  IsAnimating=true;throwTime=-1;bool audioPlayed=false;float start=OpenAmount,elapsed=0,total=CloseDuration,full=Mathf.Max(.01f,Mathf.Abs(openingAngle));
  while(elapsed<total)
  {
   if(phases.State!=BedroomPhase.NightGameplay)yield break;
   elapsed+=Time.deltaTime;
   if(elapsed<slamSeconds)Pose(start*(1-Snap.QuadIn(elapsed/slamSeconds)),0);
   else Pose(Snap.Rebound(elapsed-slamSeconds,slamSettleSeconds,slamRebound)/full,0);
   if(!audioPlayed&&elapsed/total>=closingAudioNormalizedTime){audioPlayed=true;if(closingSource&&closingClip){closingSource.clip=closingClip;closingSource.loop=false;closingSource.Play();}}
   yield return null;
  }
  Pose(0,0);if(latchClick&&clickSource){clickSource.PlayOneShot(latchClick,latchClickVolume);LatchClicks++;}
  OpenSeconds=0;ResetLatch();IsAnimating=false;closing=null;director.Release(this);Closed?.Invoke();
 }
 public void ResetClosed(){throwTime=-1;if(closing!=null)StopCoroutine(closing);closing=null;if(closingSource)closingSource.Stop();IsAnimating=false;HeadOccupiesOpening=false;OpenSeconds=0;SetOpenAmount(0);ResetLatch();if(director)director.Release(this);}
}


