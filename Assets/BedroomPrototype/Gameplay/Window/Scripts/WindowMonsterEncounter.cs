using UnityEngine;
public enum WindowMonsterState { Dormant,Knocking,Opening,HeadEmerging,AttackWarning,Retreat,Attack,SilentApproaching,FakeOut }
[DefaultExecutionOrder(35)]
public sealed class WindowMonsterEncounter : MonoBehaviour
{
 public BedroomPhaseController phases;public BedroomEncounterDirector director;public BedroomWindowPanel panel;public NightFlashlightController flashlight;
 public WindowEncounterConfig[] nightConfigs;
 public Transform visual,head,hiddenPosition,approachPosition,headPosition,attackPosition,retreatPosition;
 [Tooltip("The Eyes clips are authored relative to this anchor (outside, under the window, facing the room). The visual sits exactly here in every state; the clips do all the climbing, leaning, recoiling and pouncing.")] public Transform clipAnchor;
 [Tooltip("Plays the Eyes clips: Emerge (held on its first frame before), LeanIn, Stare, Flinch when the torch repels it, Attack.")] public MonsterAnimation anim;
 public Collider faceTarget;
 public AudioSource quietSource,aggressiveSource,latchSource,openingSource,breathingSource,retreatSource;
 public bool encountersEnabled=true,attacksEnabled=true;
 [Tooltip("Loud 2D sting when this monster attacks (plus a short camera shake). Optional.")] public AudioClip jumpscareSting;

 public bool preserveAttackTailOnLoss=true;
 public WindowMonsterState State {get;private set;}public float StateElapsed {get;private set;}public float Exposure {get;private set;}
 public bool SilentEncounter {get;private set;}
 public float RemainingDormant=>Mathf.Max(0,dormant);
 public float ReactionWindow=>(SilentEncounter?Mathf.Max(Config.requiredExposure+.5f,Config.silentReactionWindow):Mathf.Max(Config.requiredExposure+.5f,Config.reactionWindow))+director.ConcurrentDefenseGrace(this);
 public bool FakeOut {get;private set;}
 public int QuietKnockCalls {get;private set;} public int AggressiveKnockCalls {get;private set;} public int OpeningSoundCalls {get;private set;} public int ListeningSoundCalls {get;private set;}
 public int SuccessfulDefenses {get;private set;}public int FailedDefenses {get;private set;}
 public float RemainingReaction=>State==WindowMonsterState.AttackWarning?Mathf.Max(0,ReactionWindow-StateElapsed):0;
 public WindowEncounterConfig Config=>nightConfigs[Mathf.Clamp(phases&&phases.tasks?phases.tasks.CurrentDay-1:0,0,nightConfigs.Length-1)];
 public float DangerMultiplier=>panel.IsWindowOpen?Mathf.Clamp(Config.DangerWeight(panel.OpenSeconds),1,Mathf.Max(1,Config.maximumOpenMultiplier)):1;
 public bool NightActive=>phases.State==BedroomPhase.NightGameplay&&!phases.IsTransitioning&&phases.night.Running;
 public bool logDiagnostics;
 public bool CanSpawn=>NightActive&&phases.PlayerState==NightPlayerState.InBed&&encountersEnabled&&Config.encounterEnabled&&State==WindowMonsterState.Dormant&&!panel.IsAnimating;
 // Blocked behind another threat: the face stays further back and dimmer ("not yet") and leans in when its turn comes.
 public bool IsWaiting=>State==WindowMonsterState.HeadEmerging&&waitBlend>0;
 // Light on the face counts, and costs battery, only once it is fully in (AttackWarning).
 public bool FaceNotReady=>State==WindowMonsterState.HeadEmerging;
 public bool FlashlightDetectionEnabled=>phases.CanUseNightDefenses&&State==WindowMonsterState.AttackWarning;

 float waitBlend;Renderer[] visualRenderers;MaterialPropertyBlock dimBlock;static readonly int BaseColorId=Shader.PropertyToID("_BaseColor"),EmissionColorId=Shader.PropertyToID("_EmissionColor"),SmoothnessId=Shader.PropertyToID("_Smoothness");
 float dormant,nextKnock,warningScale=1,leanStart=-1;int knockCount;bool session,leased,thrown;
 float LeanSeconds=>Mathf.Max(.05f,Config.waitingLeanInSeconds);
 // The root never moves: every state keeps the visual on the clip anchor.
 void Pin(){var a=clipAnchor?clipAnchor:headPosition;if(visual&&a)visual.SetPositionAndRotation(a.position,a.rotation);}
 void Awake(){Hide();}
 float EmergeDuration=>SilentEncounter?Mathf.Max(Config.minimumEmerging,Config.silentEmergingDuration):Mathf.Max(Config.minimumEmerging,Config.emergingDuration*warningScale);
 void OnEnable(){if(phases){phases.PhaseChanged+=PhaseChanged;phases.NightPlayerStateChanged+=PlayerStateChanged;}if(panel)panel.Closed+=OnClosed;}
 void OnDisable(){if(phases){phases.PhaseChanged-=PhaseChanged;phases.NightPlayerStateChanged-=PlayerStateChanged;}if(panel)panel.Closed-=OnClosed;if(Application.isPlaying)ResetEncounter();if(breathingSource)breathingSource.Stop();}
 void PhaseChanged(BedroomPhase phase){if(phase!=BedroomPhase.NightGameplay){session=false;ResetEncounter();}}
 void PlayerStateChanged(NightPlayerState state)
 {
  if(state==NightPlayerState.InBed){LogDiagnostic("bed scheduling resumed; cooldown preserved");return;}
  bool pending=director.HasPending(this);director.CancelRequest(this);Exposure=0;
  if(State!=WindowMonsterState.Dormant){float remaining=dormant;ResetEncounter();dormant=Mathf.Max(remaining,director.ScaleDelay(Config.successCooldownRange.x));}
  LogDiagnostic(pending?"pending encounter canceled/deferred":"spawning deferred outside bed");
 }
 void LogDiagnostic(string reason){if(logDiagnostics&&(Application.isEditor||Debug.isDebugBuild))Debug.Log("[Window] "+reason+" | Encounter="+State+" | Player="+phases.PlayerState+" | Spawn="+CanSpawn+" | FlashDetection="+FlashlightDetectionEnabled+" | Open="+panel.IsWindowOpen+" | Danger="+DangerMultiplier.ToString("F1"));}
 void OnClosed(){director.CancelRequest(this);dormant=Mathf.Max(dormant,director.ScaleDelay(Config.safeClosedCooldown));}
 AudioSource[] Sources()=>new[]{quietSource,aggressiveSource,latchSource,openingSource,breathingSource,retreatSource};
 void StopAudio(AudioSource preserve=null){if(!preserve&&preserveAttackTailOnLoss&&phases&&phases.State==BedroomPhase.NightLost&&State==WindowMonsterState.Attack)preserve=breathingSource;foreach(var s in Sources())if(s&&s!=preserve)s.Stop();}
 void Play(AudioSource s,AudioClip clip,bool loop=false){if(!s||!clip)return;s.clip=clip;s.loop=loop;s.Play();}
 void Change(WindowMonsterState next)
 {
  StopAudio(State==WindowMonsterState.Opening&&next==WindowMonsterState.HeadEmerging&&!SilentEncounter?openingSource:null);
  if(next!=WindowMonsterState.HeadEmerging)SetWaitBlend(0);
  State=next;LogDiagnostic("state changed");StateElapsed=0;nextKnock=0;knockCount=0;Exposure=0;leanStart=-1;
  if(next==WindowMonsterState.Opening){thrown=false;if(!SilentEncounter&&!panel.IsWindowOpen)Play(latchSource,Config.latchRattle);} // the opening sound goes with the throw
  if(next==WindowMonsterState.AttackWarning&&!SilentEncounter){ListeningSoundCalls++;breathingSource.volume=Config.monsterBreathingVolume;breathingSource.priority=Config.breathingPriority;Play(breathingSource,Config.monsterBreathing,true);}
  if(next==WindowMonsterState.Retreat)Play(retreatSource,Config.retreating);
  if(anim)switch(next)
  {
   case WindowMonsterState.SilentApproaching:case WindowMonsterState.Opening:anim.Pose("Eyes_Emerge",0);break;
   case WindowMonsterState.HeadEmerging:anim.Play("Eyes_Emerge",EmergeDuration,true);break; // includes the dimmed wait: it holds the last frame (peeking); Eyes_LeanIn follows
   case WindowMonsterState.AttackWarning:anim.Play("Eyes_Stare");break;
   case WindowMonsterState.Retreat:anim.Play("Eyes_Flinch",Config.retreatDuration,true);break;
   case WindowMonsterState.Attack:anim.Play("Eyes_Attack",Config.attackDuration,true);break;
   case WindowMonsterState.Dormant:anim.Stop();break;
  }
  // Reuse the existing voice source after incompatible breathing has stopped.
  if(next==WindowMonsterState.Attack){breathingSource.volume=Config.attackVolume;breathingSource.priority=Config.attackPriority;Play(breathingSource,Config.attacking);}
 }
 void Update()
 {if(GamePause.IsPaused)return;
  if(!NightActive){if(phases.State!=BedroomPhase.NightGameplay&&session){session=false;ResetEncounter();}return;}
  if(!encountersEnabled||!Config.encounterEnabled){if(session){session=false;ResetEncounter();}return;}
  if(!session){session=true;ResetEncounter();}
  panel.closingClip=Config.closing;
  StateElapsed+=Time.deltaTime;
  switch(State)
  {
   case WindowMonsterState.Dormant:if(!CanSpawn){director.CancelRequest(this);break;}dormant-=Time.deltaTime;break;
   case WindowMonsterState.SilentApproaching:
    float silent=Mathf.Clamp01(StateElapsed/Mathf.Max(.1f,Config.silentApproachDuration));Pin();
    if(silent>=1){panel.HeadOccupiesOpening=true;Change(WindowMonsterState.HeadEmerging);}break;
   case WindowMonsterState.Knocking:
    float length=Mathf.Max(Config.minimumKnocking,Config.knockingDuration*warningScale);float k=Mathf.Clamp01(StateElapsed/Mathf.Max(.01f,length));panel.Rattle(StateElapsed,k);
    if(StateElapsed>=nextKnock&&!quietSource.isPlaying&&!aggressiveSource.isPlaying){var source=k<.55f?quietSource:aggressiveSource;source.volume=Mathf.Lerp(Config.quietKnockVolume,Config.aggressiveKnockVolume,k);var clip=k<.55f?Config.quietKnock:Config.aggressiveKnock;if(k<.55f)QuietKnockCalls++;else AggressiveKnockCalls++;Play(source,clip);knockCount++;nextKnock=StateElapsed+(clip?clip.length/Mathf.Max(.01f,Mathf.Abs(source.pitch)):0)+Mathf.Max(0,Mathf.Lerp(Config.knockPauseStart,Config.knockPauseEnd,k));}
    if(StateElapsed>=length){panel.ResetLatch();Change(FakeOut?WindowMonsterState.FakeOut:WindowMonsterState.Opening);}break;
   case WindowMonsterState.FakeOut:
    // The tapping stops and nothing opens; still a full encounter for pacing and cooldown.
    if(StateElapsed>=Config.fakeOutSilence)Finish();break;
   case WindowMonsterState.Opening:
    Pin(); // hidden until the panel is fully open
    // The latch keeps rattling, then the panel is thrown open so it lands at the end of Opening, just before the hands come over the sill.
    if(!panel.IsWindowOpen&&!thrown)
    {
     if(StateElapsed<Mathf.Max(0,Config.openingDuration-panel.throwSeconds))panel.Rattle(StateElapsed,1);
     else{thrown=true;panel.Throw();if(!SilentEncounter){OpeningSoundCalls++;Play(openingSource,Config.opening);}}
    }
    if(panel.IsWindowOpen){panel.HeadOccupiesOpening=true;visual.gameObject.SetActive(true);Change(WindowMonsterState.HeadEmerging);}break;
   case WindowMonsterState.HeadEmerging:
    Pin();float e=Mathf.Clamp01(StateElapsed/EmergeDuration);
    // Emerge ends peeking over the sill (held, dimmed, while it waits its turn). Once its turn is reserved it plays
    // Eyes_LeanIn (always, waited or not) onto the ledge; the reaction timer starts when that ends.
    if(leanStart<0)
    {
     bool turn=e>=1&&director.TryBeginDefense(this);SetWaitBlend(Mathf.MoveTowards(waitBlend,!turn&&director.DefenseMustWait(this)?1:0,Time.deltaTime/LeanSeconds));
     if(turn&&waitBlend<=0){leanStart=StateElapsed;if(anim)anim.Play("Eyes_LeanIn",LeanSeconds,true);}
    }
    else if(StateElapsed-leanStart>=LeanSeconds)Change(WindowMonsterState.AttackWarning);break;
   case WindowMonsterState.AttackWarning:
    Exposure=flashlight.Illuminates(faceTarget)?Exposure+Time.deltaTime:Config.resetExposureOnMiss?0:Mathf.Max(0,Exposure-Config.exposureDecayPerSecond*Time.deltaTime);
    if(Exposure>=Config.requiredExposure){SuccessfulDefenses++;if(Config.logResults)Debug.Log("Window defense succeeded; window remains open");BeginRetreat();}
    else if(StateElapsed>=ReactionWindow)Fail();break;
   case WindowMonsterState.Retreat:
    Pin();if(StateElapsed>=Config.retreatDuration)Finish();break; // Eyes_Flinch recoils and drops it out of sight
   case WindowMonsterState.Attack:
    Pin();if(StateElapsed>=Config.attackDuration){if(attacksEnabled)phases.LoseNight(LoseCause.Window);else Finish();}break; // Eyes_Attack pounces at the camera
  }
 }
 void SetWaitBlend(float value)
 {
  if(Mathf.Approximately(value,waitBlend))return;waitBlend=value;
  if(visualRenderers==null)visualRenderers=visual.GetComponentsInChildren<Renderer>(true);if(dimBlock==null)dimBlock=new MaterialPropertyBlock();
  float brightness=Mathf.Lerp(1,Config.waitingBrightness,Mathf.SmoothStep(0,1,waitBlend));
  foreach(var r in visualRenderers)
  {
   var materials=r.sharedMaterials;
   for(int i=0;i<materials.Length;i++)
   {
    if(waitBlend<=0||!materials[i]){r.SetPropertyBlock(null,i);continue;}
    dimBlock.Clear();Dim(materials[i],BaseColorId,brightness);Dim(materials[i],EmissionColorId,brightness);if(materials[i].HasProperty(SmoothnessId))dimBlock.SetFloat(SmoothnessId,materials[i].GetFloat(SmoothnessId)*Mathf.InverseLerp(Config.waitingBrightness,1,brightness));r.SetPropertyBlock(dimBlock,i);
   }
  }
 }
 void Dim(Material m,int id,float brightness){if(!m.HasProperty(id))return;var c=m.GetColor(id);dimBlock.SetColor(id,new Color(c.r*brightness,c.g*brightness,c.b*brightness,c.a));}
 // The lean and the head turn are in the Eyes clips; nothing overrides the bones here.
 void LateUpdate(){if(!NightActive||!visual.gameObject.activeSelf)return;breathingSource.transform.position=head.position;}
 bool TryBegin(bool forced){if(!Application.isPlaying||!CanSpawn||!encountersEnabled||!Config.encounterEnabled||State!=WindowMonsterState.Dormant||panel.IsAnimating)return false;bool allowed=forced?director.TryAcquire(this):director.RequestScheduled(this,DangerMultiplier);if(!allowed)return false;leased=true;session=true;warningScale=1-Mathf.Clamp01((DangerMultiplier-1)/Mathf.Max(.01f,Config.maximumOpenMultiplier-1))*.25f;SilentEncounter=panel.IsWindowOpen;FakeOut=!SilentEncounter&&director.RollChance(Config.fakeOutChance);StopAudio();if(SilentEncounter){visual.gameObject.SetActive(true);Pin();Change(WindowMonsterState.SilentApproaching);}/* Emerge frame 1 is below the sill, out of sight */else Change(WindowMonsterState.Knocking);return true;}
 public bool ForceStartEncounter()=>TryBegin(true);
 [ContextMenu("Force window encounter (night Play mode)")]void ForceMenu(){ForceStartEncounter();}
 public void ForceRetreat(){if(!NightActive||State==WindowMonsterState.Dormant)return;BeginRetreat();}
 void BeginRetreat(){Change(WindowMonsterState.Retreat);}
 // Director: a wrong defense while its face is in the frame.
 public void FailWrongDefense(){if(NightActive&&State==WindowMonsterState.AttackWarning)Fail();}
 void Fail(){FailedDefenses++;if(attacksEnabled)phases.PlayJumpscare(jumpscareSting);if(Config.logResults)Debug.Log("Window defense failed: face not illuminated continuously");phases.SetObservationLock(this,true);Change(WindowMonsterState.Attack);}
 void Finish(){Release();Hide();panel.HeadOccupiesOpening=false;Change(WindowMonsterState.Dormant);dormant=director.SampleCooldown(Config.successCooldownRange);FakeOut=false;phases.SetObservationLock(this,false);}
 void Release(){if(director){director.CancelRequest(this);if(leased)director.Release(this);}leased=false;}
 void Hide(){if(visual){visual.gameObject.SetActive(false);Pin();}if(faceTarget)faceTarget.enabled=true;}
 public void ResetEncounter(){Release();StopAudio();SetWaitBlend(0);State=WindowMonsterState.Dormant;StateElapsed=Exposure=0;dormant=0;SilentEncounter=FakeOut=false;Hide();if(anim)anim.Stop();if(panel){panel.HeadOccupiesOpening=false;panel.ResetLatch();}if(phases)phases.SetObservationLock(this,false);}
 public void SetEncountersEnabled(bool value){encountersEnabled=value;if(!value)ResetEncounter();}
 public string Cue=>!NightActive||!director.CuesVisible(Config.textCues)||(SilentEncounter&&State!=WindowMonsterState.Dormant&&!Config.showSilentAttackDebugCue)?"":State==WindowMonsterState.FakeOut?GameText.Cue("window.fakeOut"):State==WindowMonsterState.AttackWarning?GameText.Cue("window.aim"):State==WindowMonsterState.Knocking?GameText.Cue("window.knocking"):State==WindowMonsterState.Opening?GameText.Cue("window.opening"):State==WindowMonsterState.HeadEmerging?GameText.Cue("window.emerging"):State==WindowMonsterState.Retreat?GameText.Cue("window.retreat"):panel.IsWindowOpen?GameText.Cue("window.open"):"";
}









