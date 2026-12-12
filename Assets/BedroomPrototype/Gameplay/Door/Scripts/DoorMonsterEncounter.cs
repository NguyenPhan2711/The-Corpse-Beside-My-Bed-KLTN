using UnityEngine;
public enum DoorMonsterState { Dormant, Approaching, GentleKnocking, AggressiveKnocking, DoorOpening, Listening, Retreat, Attack, FakeRetreat }
[DefaultExecutionOrder(30)]
public sealed class DoorMonsterEncounter : MonoBehaviour
{
 public BedroomPhaseController phases;
 public HoldBreathController breath;
 public BedroomEncounterDirector director;
 public DoorEncounterConfig[] nightConfigs;
 public Transform hinge, handle, visual, head, distantAnchor, outsideAnchor, doorwayAnchor, attackAnchor;
 [Tooltip("Plays the Ears clips: DoorOpen while the door opens, Listen while listening (and walking away), Attack.")] public MonsterAnimation anim;
 public AudioSource distantSource, approachSource, gentleSource, aggressiveSource, handleSource, creakSource, listeningSource, retreatSource, attackSource;
 public bool encountersEnabled=true, attacksEnabled=true;
 [Tooltip("Loud 2D sting when this monster attacks (plus a short camera shake). Optional.")] public AudioClip jumpscareSting;

 public bool preserveAttackTailOnLoss=true;
 public DoorMonsterState State {get;private set;}
 public float StateElapsed {get;private set;}
 public float RemainingDormant=>Mathf.Max(0,dormant);
 public float RemainingListening=>State==DoorMonsterState.Listening?Mathf.Max(0,ReactionGrace+Config.listeningDuration-StateElapsed):0;
 // Includes the extra grace when this defense started while another one was running.
 public float ReactionGrace=>Config.reactionGrace+director.ConcurrentDefenseGrace(this);
 public bool FakeOut {get;private set;}
 public int SuccessfulDefenses {get;private set;} public int FailedDefenses {get;private set;}
 public int Bangs {get;private set;}
 // Times the door was slammed shut (Door_Slam), separate from Bangs (thrown open).
 public int Slams {get;private set;}
 public DoorEncounterConfig Config=>nightConfigs[Mathf.Clamp(phases.tasks.CurrentDay-1,0,nightConfigs.Length-1)];
 public bool NightActive=>phases.State==BedroomPhase.NightGameplay&&phases.night.Running;
 Quaternion hingeClosed,handleClosed,visualRest; float dormant, nextKnock; int gentleKnockCount; bool session, leased,openingAudioPending,closingAudioPlayed,bangPlayed,caughtStanding; Vector3 attackStart,attackGoal; Quaternion attackRotation;
 void Awake(){hingeClosed=hinge.localRotation;handleClosed=handle.localRotation;visualRest=visual.localRotation;}
 void OnEnable(){if(phases)phases.PhaseChanged+=PhaseChanged;if(breath)breath.Gasped+=OnGasp;}
 void OnDisable(){if(phases)phases.PhaseChanged-=PhaseChanged;if(breath)breath.Gasped-=OnGasp;ResetEncounter();if(attackSource)attackSource.Stop();}
 public bool DetectsBreathing=>NightActive&&State==DoorMonsterState.Listening&&(breath.IsGasping||(!director.DeferBedAttack(this)&&StateElapsed>=ReactionGrace&&!breath.IsQuiet));
 void OnGasp(){if(NightActive&&State==DoorMonsterState.Listening)Fail();}
 // Director: a wrong defense while it listens.
 public void FailWrongDefense(){if(NightActive&&State==DoorMonsterState.Listening)Fail("wrong defense");}
 void PhaseChanged(BedroomPhase value){if(value!=BedroomPhase.NightGameplay){session=false;ResetEncounter();}}
 void StopAudio(AudioSource preserve=null){if(!preserve&&preserveAttackTailOnLoss&&phases&&phases.State==BedroomPhase.NightLost&&State==DoorMonsterState.Attack)preserve=attackSource;foreach(var s in Sources())if(s&&s!=preserve)s.Stop();}
 AudioSource[] Sources()=>new[]{distantSource,approachSource,gentleSource,aggressiveSource,handleSource,creakSource,listeningSource,retreatSource,attackSource};
 void Play(AudioSource source,AudioClip clip,bool loop=false){if(!source||!clip)return;source.clip=clip;source.loop=loop;source.Play();}
 void Change(DoorMonsterState next)
 {
  // An opening tail may finish naturally; footsteps/knocks never leak into Listening.
  StopAudio(State==DoorMonsterState.DoorOpening&&next==DoorMonsterState.Listening?creakSource:null);
  State=next;StateElapsed=0;nextKnock=0;gentleKnockCount=0;
  switch(next)
  {
   case DoorMonsterState.Approaching:
    approachSource.transform.position=distantAnchor.position;approachSource.volume=Config.approachStartVolume;
    Play(approachSource,Config.approachingFootsteps?Config.approachingFootsteps:Config.distantFootsteps,Config.loopFootsteps);break;
   case DoorMonsterState.DoorOpening:
    openingAudioPending=Quaternion.Angle(hinge.localRotation,hingeClosed)<1;bangPlayed=false;Play(handleSource,Config.handleTurning);visual.localRotation=visualRest;if(anim)anim.Play("Ears_DoorOpen",Config.handleDuration+Config.openingDuration,true);break;
   case DoorMonsterState.Listening:director.BeginBedDefense(this);Play(listeningSource,Config.monsterListening,true);if(anim)anim.Play("Ears_Listen");break;
   case DoorMonsterState.Retreat:
    closingAudioPlayed=bangPlayed=false;retreatSource.transform.position=outsideAnchor.position;retreatSource.volume=Config.retreatStartVolume;
    Play(retreatSource,Config.retreating,Config.loopFootsteps);break;
   case DoorMonsterState.FakeRetreat:
    retreatSource.transform.position=outsideAnchor.position;retreatSource.volume=Config.retreatStartVolume;
    Play(retreatSource,Config.retreating,Config.loopFootsteps);break;
   case DoorMonsterState.Attack:attackSource.transform.position=head.position;Play(attackSource,Config.attacking);if(anim)anim.Play("Ears_Attack",Config.attackDuration,true);break;
  }
 }
 void Update()
 {if(GamePause.IsPaused)return;
  if(!NightActive||!encountersEnabled||!Config.encounterEnabled){if(session||State!=DoorMonsterState.Dormant){session=false;ResetEncounter();}return;}
  if(!session){session=true;ResetEncounter();}
  StateElapsed+=Time.deltaTime;
  switch(State){
   case DoorMonsterState.Dormant:dormant-=Time.deltaTime;break;
   case DoorMonsterState.Approaching:
    float a=Mathf.Clamp01(StateElapsed/Mathf.Max(.01f,Config.footstepsDuration));approachSource.transform.position=Vector3.Lerp(distantAnchor.position,outsideAnchor.position,a);approachSource.volume=Mathf.Lerp(Config.approachStartVolume,Config.approachEndVolume,a);
    if(StateElapsed>=Config.footstepsDuration){approachSource.Stop();distantSource.Stop();}if(StateElapsed>=Config.footstepsDuration+Config.approachSilence)Change(DoorMonsterState.GentleKnocking);break;
   case DoorMonsterState.GentleKnocking:Knock(false);if(StateElapsed>=Config.gentleDuration)Change(DoorMonsterState.AggressiveKnocking);break;
   case DoorMonsterState.AggressiveKnocking:
    if(StateElapsed<Config.aggressiveDuration){Knock(true);float p=Mathf.Clamp01(StateElapsed/Mathf.Max(.01f,Config.aggressiveDuration));hinge.localRotation=hingeClosed*Quaternion.Euler(0,Mathf.Sin(StateElapsed*55)*p*.45f,0);handle.localRotation=handleClosed*Quaternion.Euler(0,0,Mathf.Sin(StateElapsed*65)*p*5);}
    else {StopAudio();hinge.localRotation=hingeClosed;handle.localRotation=handleClosed;}if(StateElapsed>=Config.aggressiveDuration+Config.silenceAfterBanging){if(FakeOut)Change(DoorMonsterState.FakeRetreat);else if(phases.PlayerUpAtNight)CaughtStanding();else Change(DoorMonsterState.DoorOpening);}break;
   case DoorMonsterState.DoorOpening:
   {
    // Handle snaps round and wiggles; the door jolts ajar as the hand grabs the edge, trembles, then is thrown open and bounces.
    float total=Config.handleDuration+Config.openingDuration,s=StateElapsed,crack=Mathf.Max(Config.handleDuration,Config.crackAt*total),bang=Mathf.Max(crack,Config.bangAt*total);
    float wiggle=s>Config.handleTurnSeconds&&s<crack?Snap.Bounce(s-Config.handleTurnSeconds,Mathf.Max(.05f,crack-Config.handleTurnSeconds),Config.handleWiggle,3):0;
    handle.localRotation=handleClosed*Quaternion.Euler(0,0,-28*Snap.ExpoOut(s/Config.handleTurnSeconds)+wiggle);
    SetDoorAngle(OpeningAngle(s,crack,bang));
    if(s>=crack){visual.gameObject.SetActive(true);if(openingAudioPending){openingAudioPending=false;Play(creakSource,Config.doorCreaking);}}
    if(s>=bang&&!bangPlayed){bangPlayed=true;Bang();}
    float walk=s<bang?Config.holdApproach:Mathf.Lerp(Config.holdApproach,1,Snap.ExpoOut((s-bang)/Mathf.Max(.05f,total-bang)));
    visual.position=Vector3.Lerp(outsideAnchor.position,doorwayAnchor.position,walk);if(s>=total&&director.TryBeginDefense(this))Change(DoorMonsterState.Listening);break;
   }
   case DoorMonsterState.Listening:
    FacePlayer();if(breath.IsGasping){Fail();break;}if(director.DeferBedAttack(this)&&!breath.IsQuiet){StateElapsed-=Time.deltaTime;break;}if(phases.PlayerState!=NightPlayerState.InBed){Fail();break;}if(StateElapsed>=ReactionGrace&&!breath.IsQuiet){Fail();break;}if(StateElapsed>=ReactionGrace+Config.listeningDuration){SuccessfulDefenses++;if(Config.logResults)Debug.Log("Door defense succeeded");Change(DoorMonsterState.Retreat);}break;
   case DoorMonsterState.Retreat:
    float r=Mathf.Clamp01(StateElapsed/Mathf.Max(.01f,Config.retreatDuration));visual.position=Vector3.Lerp(doorwayAnchor.position,outsideAnchor.position,Mathf.Clamp01(r*2));
    // Slammed shut once it is out of the doorway: accelerates into the frame, kicks back a little, settles.
    float slam=StateElapsed-Config.slamAt*Config.retreatDuration,full=Mathf.Abs(Config.openingAngle);
    SetDoorAngle(Mathf.Sign(Config.openingAngle)*(slam<0?full:slam<Config.slamSeconds?full*(1-Snap.QuadIn(slam/Config.slamSeconds)):Snap.Rebound(slam-Config.slamSeconds,Config.slamSettleSeconds,Config.slamRebound)));
    if(slam>=0&&!closingAudioPlayed){closingAudioPlayed=true;Play(creakSource,Config.doorClosing);}if(slam>=Config.slamSeconds&&!bangPlayed){bangPlayed=true;Slam();}retreatSource.transform.position=Vector3.Lerp(outsideAnchor.position,distantAnchor.position,r);retreatSource.volume=Mathf.Lerp(Config.retreatStartVolume,0,r);if(r>=1)FinishCooldown();break;
   case DoorMonsterState.FakeRetreat:
    // Footsteps walk away without the door opening; counts as a full encounter for pacing and cooldown.
    float f=Mathf.Clamp01(StateElapsed/Mathf.Max(.01f,Config.retreatDuration));retreatSource.transform.position=Vector3.Lerp(outsideAnchor.position,distantAnchor.position,f);retreatSource.volume=Mathf.Lerp(Config.retreatStartVolume,0,f);if(f>=1)FinishCooldown();break;
   case DoorMonsterState.Attack:
    if(caughtStanding)AimAttack();float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(StateElapsed/Mathf.Max(.01f,Config.attackDuration)));visual.SetPositionAndRotation(Vector3.Lerp(attackStart,attackGoal,t),attackRotation);if(t>=1){if(attacksEnabled)phases.LoseNight(LoseCause.Door);else FinishCooldown();}break;
  }
 }
 void LateUpdate(){if(State==DoorMonsterState.Attack&&attackSource)attackSource.transform.position=head.position;}
 void Knock(bool aggressive)
 {
  var source=aggressive?aggressiveSource:gentleSource;if(StateElapsed<nextKnock||source.isPlaying)return;
  float p=Mathf.Clamp01(StateElapsed/Mathf.Max(.01f,aggressive?Config.aggressiveDuration:Config.gentleDuration));
  source.volume=aggressive?Mathf.Lerp(Config.aggressiveStartVolume,Config.aggressiveEndVolume,p):Mathf.Lerp(Config.gentleStartVolume,Config.gentleEndVolume,p);
  var clip=aggressive?Config.aggressiveKnocking:Config.gentleKnocking;Play(source,clip);gentleKnockCount++;
  float pause=aggressive?Mathf.Lerp(Config.aggressivePauseStart,Config.aggressivePauseEnd,p):Mathf.Lerp(Config.gentlePauseStart,Config.gentlePauseEnd,p);
  nextKnock=StateElapsed+(clip?clip.length/Mathf.Max(.01f,Mathf.Abs(source.pitch)):0)+Mathf.Max(0,pause);
 }
 void SetDoorAngle(float degrees){hinge.localRotation=hingeClosed*Quaternion.Euler(0,degrees,0);}
 // Signed door angle s seconds into DoorOpening: shut, jolt to crackAngle (expo-out), tremble, throw past the stop (expo-out), two bounces.
 float OpeningAngle(float s,float crack,float bang)
 {
  var c=Config;float full=Mathf.Abs(c.openingAngle),a;
  if(s<crack)a=0;
  else if(s<bang){float held=s-crack-c.crackSeconds;a=c.crackAngle*Snap.ExpoOut((s-crack)/c.crackSeconds)+(held>0?c.holdTremble*Mathf.Clamp01(held/.1f)*(Mathf.Sin(s*47)*.6f+Mathf.Sin(s*83)*.4f):0);}
  else if(s<bang+c.throwSeconds)a=Mathf.Lerp(c.crackAngle,full+c.throwOvershoot,Snap.ExpoOut((s-bang)/c.throwSeconds));
  else a=full+Snap.Bounce(s-bang-c.throwSeconds,c.bounceSeconds,c.throwOvershoot,2);
  return Mathf.Sign(c.openingAngle)*a;
 }
 void Bang(){Bangs++;if(Config.doorBang&&creakSource)creakSource.PlayOneShot(Config.doorBang,Config.doorBangVolume);}
 // On the frame the door hits the frame (end of the slam), 3D at the door.
 void Slam(){Slams++;var clip=Config.doorSlam?Config.doorSlam:Config.doorBang;if(clip&&creakSource)creakSource.PlayOneShot(clip,Config.doorSlam?Config.doorSlamVolume:Config.doorBangVolume);}
 // The whole body turns (yaw only) toward the bed; the head moves only as the Ears clips have it. Not while opening: the hand is on the door.
 void FacePlayer(){var to=phases.view.transform.position-visual.position;to.y=0;if(to.sqrMagnitude<1e-4f)return;visual.rotation=Quaternion.Slerp(visual.rotation,Quaternion.LookRotation(to,Vector3.up),Time.deltaTime*3);}
 void Fail(string reason="breathing or involuntary gasp"){FailedDefenses++;if(attacksEnabled)phases.PlayJumpscare(jumpscareSting);if(Config.logResults)Debug.Log("Door defense failed: "+reason);attackStart=visual.position;AimAttack();phases.SetObservationLock(this,true);Change(DoorMonsterState.Attack);}
 // The head ends at attackAnchor in front of the bed camera, or, for a standing player, the same distance in front of their camera.
 void AimAttack()
 {
  var view=phases.view.transform;attackRotation=Quaternion.LookRotation(-view.forward,Vector3.up);
  var target=caughtStanding?view.position+view.forward*Vector3.Distance(attackAnchor.position,phases.nightCameraAnchor.position):attackAnchor.position;
  attackGoal=target-attackRotation*visual.InverseTransformPoint(head.position);
 }
 // Out of bed when it opens the door: the door is thrown open and it comes straight at the player (Ears_Attack from the doorway).
 void CaughtStanding()
 {
  Change(DoorMonsterState.DoorOpening);caughtStanding=true;openingAudioPending=false;
  handle.localRotation=handleClosed*Quaternion.Euler(0,0,-28);SetDoorAngle(Config.openingAngle);
  visual.gameObject.SetActive(true);visual.position=doorwayAnchor.position;var to=phases.view.transform.position-visual.position;to.y=0;if(to.sqrMagnitude>1e-4f)visual.rotation=Quaternion.LookRotation(to,Vector3.up);
  phases.FreezeForAttack();phases.TurnCameraToward(head.position,Config.attackDuration*.35f);Fail("out of bed when the door opened");bangPlayed=true;Bang();
 }
 void FinishCooldown(){ResetEncounter();dormant=director.SampleCooldown(Config.cooldown);}
public bool ForceStartEncounter(){if(!Application.isPlaying||!NightActive||!encountersEnabled||!Config.encounterEnabled||State!=DoorMonsterState.Dormant||!director.TryAcquire(this))return false;leased=true;session=true;FakeOut=director.RollChance(Config.fakeOutChance);Change(DoorMonsterState.Approaching);return true;}
 [ContextMenu("Force encounter (night Play mode)")]void ForceMenu(){ForceStartEncounter();}
 [ContextMenu("Reset encounter")]public void ResetEncounter(){if(director)director.CancelRequest(this);if(leased&&director)director.Release(this);leased=false;caughtStanding=false;StopAudio();State=DoorMonsterState.Dormant;StateElapsed=0;dormant=0;FakeOut=false;if(visual)visual.gameObject.SetActive(false);if(hinge)hinge.localRotation=hingeClosed;if(handle)handle.localRotation=handleClosed;if(visual)visual.localRotation=visualRest;if(anim)anim.Stop();if(phases)phases.SetObservationLock(this,false);}
 public void SetEncountersEnabled(bool value){encountersEnabled=value;if(!value)ResetEncounter();}
 public string Cue=>HintCue.Length>0?HintCue:StateCue;
 // Standing while it comes: "Get back in bed!" on every night (the Hints setting still hides it).
 public bool WarningStage=>State==DoorMonsterState.Approaching||State==DoorMonsterState.GentleKnocking||State==DoorMonsterState.AggressiveKnocking;
 public string HintCue=>NightActive&&WarningStage&&phases.PlayerState!=NightPlayerState.InBed?GameText.Cue("cue.getBackToBed"):!NightActive||!director.CuesVisible(Config.textCues)||State==DoorMonsterState.Dormant?"":State==DoorMonsterState.FakeRetreat?GameText.Cue("door.fakeOut"):State==DoorMonsterState.Listening?(phases.PlayerState==NightPlayerState.InBed?GameText.Cue("door.listening"):GameText.Cue("door.returnToBed")):State==DoorMonsterState.DoorOpening?GameText.Cue("door.opening"):State==DoorMonsterState.Retreat?GameText.Cue("door.retreat"):State==DoorMonsterState.AggressiveKnocking&&StateElapsed>=Config.aggressiveDuration?GameText.Cue("door.silence"):"";
 // Developer-only state text ("Door: Approaching"), used when there is no player-facing cue line for the state.
 public string StateCue=>!NightActive||!director.CuesVisible(Config.textCues)||State==DoorMonsterState.Dormant?"":GameText.Get(GameText.Cues,StateCueKeys[(int)State],"Door: "+State);
 static readonly string[] StateCueKeys={"door.state.Dormant","door.state.Approaching","door.state.GentleKnocking","door.state.AggressiveKnocking","door.state.DoorOpening","door.state.Listening","door.state.Retreat","door.state.Attack"};
}










