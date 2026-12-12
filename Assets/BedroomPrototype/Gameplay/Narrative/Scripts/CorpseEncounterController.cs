using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public enum CorpseEncounterState{Dormant,Beckoning,Reaching,Resisting,Retreat,Surrender}
// Night 3: the corpse beside the bed. T20: the body is moved only by the Blender clips (Corpse_Night3.controller on
// CorpseGlass); the Animator runs only during the encounter and is switched off at the end of Retreat, when the pose is
// back at rest. Resisting (hold Q while facing him) is felt through tugs synced to Struggle's two pulls per loop.
[DefaultExecutionOrder(-30)]
public sealed class CorpseEncounterController:MonoBehaviour
{
 public BedroomPhaseController phases;public BedroomEncounterDirector director;public CorpseGlassReveal reveal;public CorpseEncounterConfig config;public Transform bodyRoot,head,mattress;public AudioSource creakSource;public TMPro.TMP_Text cue;
 [Tooltip("Unused since T20: the clips move the arm (the grabbing hand is hand_R).")]public Transform reachingArm;
 [Header("Clips (T20)")]public Animator animator;[Tooltip("The grabbing hand (hand_R): Corpse_Tug plays here.")]public Transform hand;
 public AudioClip jumpscareSting,tugClip,breathIn,breathOut,gasp,heartbeatFast,heartbeatCalm;
 [Range(0,1)]public float tugVolume=.9f,effortVolume=.6f,heartbeatVolume=.5f,calmVolume=.4f,gaspVolume=.8f;
 [Header("Resist feel")][Tooltip("Camera jerk toward the corpse per tug (metres, degrees of yaw).")]public float tugDistance=.04f,tugYaw=3;
 [Min(.01f)]public float tugInSeconds=.06f,tugOutSeconds=.35f;[Tooltip("Struggle tug times within one loop (seconds of the clip).")]public float[] tugTimes={.125f,1.125f};
 [Range(0,3)]public float trembleDegrees=.4f;[Range(0,1)]public float lookSensitivity=.35f,tugVignette=.45f;[Min(0)]public float breakFreeShove=.06f;
 [Header("Surrender")]public float surrenderSpeed=1.4f,surrenderTugScale=1.6f,surrenderYaw=6;[Tooltip("The jumpscare starts this long before Surrender's configured end; then the clip, the cut and the black hold.")]public float jumpscareLead=1;
 public float fovPunch=8,fovPunchSeconds=.08f,punchShake=.05f,punchShakeSeconds=.3f,blackHoldSeconds=.4f;
 public InputAction resistAction=new InputAction("Resist corpse",InputActionType.Button,"<Keyboard>/q");public bool encountersEnabled=true;
 public CorpseEncounterState State{get;private set;}public float StateElapsed{get;private set;}public float PullProgress{get;private set;}public float ResistanceProgress{get;private set;}public float RemainingDormant{get;private set;}public float CameraDrop{get;private set;}public int SuccessfulDefenses{get;private set;}public int FailedDefenses{get;private set;}
 public int Tugs{get;private set;}public int JumpscareStings{get;private set;}public bool JumpscareStarted=>jumpscareAt>=0;public bool AnimatorRunning=>animator&&animator.enabled;
 public bool BlocksOtherDefenses=>State==CorpseEncounterState.Resisting||State==CorpseEncounterState.Surrender;
 public bool NightActive=>phases.State==BedroomPhase.NightGameplay&&phases.night.Running&&phases.tasks.CurrentDay==3&&reveal.Finished;
 public bool BedAvailable=>NightActive&&phases.PlayerState==NightPlayerState.InBed&&!phases.IsTransitioning&&!phases.ui.ModalOpen;
 public bool FacingCorpse=>Vector3.Angle(phases.view.transform.forward,head.position-phases.view.transform.position)<=config.gazeDegrees;
 public bool CanPauseForTravel=>State==CorpseEncounterState.Beckoning||State==CorpseEncounterState.Reaching;
 public bool IsPaused=>!BedAvailable;public bool InputActive=>resistAction.enabled;public bool RequiresRelease=>requireRelease;
 // Mouse-look is heavier while he pulls (BedroomPhaseController multiplies the night look by this).
 public float LookScale=>State==CorpseEncounterState.Resisting||State==CorpseEncounterState.Surrender?lookSensitivity:1;
 public Transform[] Bones=>bones;public Vector3 RestPosition(int i)=>restPosition[i];public Quaternion RestRotation(int i)=>restRotation[i];
 Vector3 bodyHome,mattressHome;Quaternion bodyRotation;bool leased,requireRelease,listenerPaused,breathOutNext=true;float resistanceStartPull,pullGrace,lastStruggleTime=-1,tugAt=-9,shoveAt=-9,jumpscareAt=-1,cutAt=-1,fovBase=-1,restoreBlend,breakFreeAt=-9;
 Transform[] bones=new Transform[0];Vector3[] restPosition,blendPosition;Quaternion[] restRotation,blendRotation;AudioSource tugSource,effortSource,heartSource,calmSource,stingSource;Volume volume;VolumeProfile profile;SkinnedMeshRenderer[] skins=new SkinnedMeshRenderer[0];
 static readonly int BeckonState=Animator.StringToHash("Beckon"),ReachState=Animator.StringToHash("Reach"),StruggleState=Animator.StringToHash("Struggle"),RetreatState=Animator.StringToHash("Retreat"),JumpscareState=Animator.StringToHash("Jumpscare");
 const float BeckonLength=5,ReachLength=4,StruggleLength=2,RetreatLength=1.1667f,JumpscareLength=.75f;
 void Awake()
 {
  bodyHome=bodyRoot.localPosition;bodyRotation=bodyRoot.localRotation;mattressHome=mattress.localPosition;
  if(animator){animator.enabled=false;skins=animator.GetComponentsInChildren<SkinnedMeshRenderer>(true);bones=skins.SelectMany(s=>s.bones).Where(b=>b).Distinct().ToArray();}
  restPosition=bones.Select(b=>b.localPosition).ToArray();restRotation=bones.Select(b=>b.localRotation).ToArray();blendPosition=new Vector3[bones.Length];blendRotation=new Quaternion[bones.Length];
  tugSource=Source("Corpse tug",false);tugSource.spatialBlend=1;tugSource.minDistance=.4f;tugSource.maxDistance=6;tugSource.rolloffMode=AudioRolloffMode.Linear;
  effortSource=Source("Corpse effort",false);heartSource=Source("Corpse heartbeat",true);calmSource=Source("Corpse calm heartbeat",true);stingSource=Source("Corpse jumpscare",false);stingSource.ignoreListenerPause=true;stingSource.priority=0;
  profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.hideFlags=HideFlags.DontSave;var vignette=profile.Add<Vignette>(true);vignette.color.Override(Color.black);vignette.intensity.Override(.55f);vignette.smoothness.Override(.4f);
  var go=new GameObject("Corpse tug vignette");go.transform.SetParent(transform,false);volume=go.AddComponent<Volume>();volume.isGlobal=true;volume.priority=95;volume.sharedProfile=profile;volume.weight=0;
 }
 AudioSource Source(string name,bool loop){var go=new GameObject(name);go.transform.SetParent(transform,false);var s=GameAudio.NewSource(go,GameAudio.Channel.Sfx,loop);return s;}
 void OnEnable(){if(phases){phases.PhaseChanged+=PhaseChanged;phases.NightPlayerStateChanged+=PlayerStateChanged;phases.night.Began+=NewNight;}}
 void OnDisable(){if(phases){phases.PhaseChanged-=PhaseChanged;phases.NightPlayerStateChanged-=PlayerStateChanged;phases.night.Began-=NewNight;}ResetEncounter();}
 void OnDestroy(){resistAction.Dispose();if(profile)Destroy(profile);PostProcessingRequests.Set(this,false);}
 void NewNight(){ResetEncounter();RemainingDormant=director?director.ScaleDelay(config.initialDelay):config.initialDelay;requireRelease=Keyboard.current!=null&&Keyboard.current.qKey.isPressed;}
 void PhaseChanged(BedroomPhase phase){if(phase!=BedroomPhase.NightGameplay)ResetEncounter();}
 // Leaving the bed pauses a warning or a pull (the clip freezes); a struggle drops back to the reach.
 void PlayerStateChanged(NightPlayerState state){requireRelease=Keyboard.current!=null&&Keyboard.current.qKey.isPressed;if(state!=NightPlayerState.InBed){resistAction.Disable();director.SuspendDefense(this);if(State==CorpseEncounterState.Resisting){State=CorpseEncounterState.Reaching;ResistanceProgress=0;CrossFade(ReachState,.25f,ReachLength*.999f);}CameraDrop=0;}}
 // Director: a wrong defense while it reaches for the player.
 public void FailWrongDefense(){if(NightActive&&State==CorpseEncounterState.Reaching)Change(CorpseEncounterState.Surrender);}
 void Change(CorpseEncounterState next)
 {
  var previous=State;State=next;StateElapsed=0;
  if(next==CorpseEncounterState.Resisting){resistanceStartPull=PullProgress;ResistanceProgress=0;phases.ClearHeldDefenses();CrossFade(StruggleState,.25f);lastStruggleTime=-1;}
  if(next==CorpseEncounterState.Reaching){if(previous==CorpseEncounterState.Resisting)CrossFade(ReachState,.25f,ReachLength*.999f);else{CrossFade(ReachState,.3f);FadeIn(heartSource,heartbeatFast,heartbeatVolume);}}
  if(next==CorpseEncounterState.Retreat){CrossFade(RetreatState,.1f);breakFreeAt=shoveAt=Time.time;if(gasp)effortSource.PlayOneShot(gasp,gaspVolume);if(heartbeatCalm){calmSource.clip=heartbeatCalm;calmSource.volume=0;calmSource.Play();}}
  if(next==CorpseEncounterState.Surrender){FailedDefenses++;phases.SetObservationLock(this,true);phases.ClearHeldDefenses();if(previous!=CorpseEncounterState.Resisting)CrossFade(StruggleState,.15f);lastStruggleTime=-1;}
  if(next==CorpseEncounterState.Beckoning){if(creakSource&&config.creak)creakSource.PlayOneShot(config.creak);EnableAnimator();Play(BeckonState);}
 }
 public bool CanSpawn=>encountersEnabled&&isActiveAndEnabled&&BedAvailable&&State==CorpseEncounterState.Dormant&&RemainingDormant<=0;
 bool Begin(bool force){if(!encountersEnabled||!BedAvailable||State!=CorpseEncounterState.Dormant||(!force&&RemainingDormant>0)||!director.TryAcquire(this))return false;leased=true;requireRelease=Keyboard.current!=null&&Keyboard.current.qKey.isPressed;PullProgress=ResistanceProgress=0;Change(CorpseEncounterState.Beckoning);return true;}
 public bool ForceStartEncounter()=>Application.isPlaying&&Begin(true);public bool StartScheduledEncounter()=>Application.isPlaying&&Begin(false);
 void Update()
 {if(GamePause.IsPaused)return;
  if(cue){cue.gameObject.SetActive(BedAvailable&&State!=CorpseEncounterState.Dormant&&director.CuesVisible(config.showTextCues)&&GameSettings.HintsOn);cue.text=State==CorpseEncounterState.Beckoning?GameText.Cue("corpse.beckoning"):State==CorpseEncounterState.Reaching?GameText.Cue("corpse.reaching"):State==CorpseEncounterState.Resisting?GameText.Cue("corpse.resisting"):"";}
  bool held=Keyboard.current!=null&&Keyboard.current.qKey.isPressed;if(!held)requireRelease=false;
  UpdateAudio();
  if(!encountersEnabled||!NightActive){if(State!=CorpseEncounterState.Dormant||CameraDrop>0)ResetEncounter();resistAction.Disable();return;}
  if(!BedAvailable){resistAction.Disable();CameraDrop=0;SetSpeed(0);return;}
  if(State==CorpseEncounterState.Reaching||State==CorpseEncounterState.Resisting)resistAction.Enable();else resistAction.Disable();
  if((State==CorpseEncounterState.Reaching||State==CorpseEncounterState.Resisting)&&!director.TryBeginDefense(this)){resistAction.Disable();SetSpeed(0);return;}
  StateElapsed+=Time.deltaTime;
  switch(State)
  {
   case CorpseEncounterState.Dormant:RemainingDormant=Mathf.Max(0,RemainingDormant-Time.deltaTime);break;
   case CorpseEncounterState.Beckoning:
    SetSpeed(BeckonLength/Mathf.Max(.1f,config.beckoningSeconds));
    if(StateElapsed>=config.beckoningSeconds&&director.TryBeginDefense(this)){director.BeginBedDefense(this);Change(CorpseEncounterState.Reaching);pullGrace=director.ConcurrentDefenseGrace(this);}break;
   case CorpseEncounterState.Reaching:
    SetSpeed(ReachLength/Mathf.Max(.1f,config.reachingSeconds)); // holds on its last frame if time is left
    if(!requireRelease&&resistAction.IsPressed()&&FacingCorpse){Change(CorpseEncounterState.Resisting);break;}
    if(pullGrace>0){pullGrace-=Time.deltaTime;break;} // Extra time when this pull started during another defense.
    PullProgress=Mathf.Clamp01(PullProgress+Time.deltaTime/Mathf.Max(.1f,config.reachingSeconds));if(PullProgress>=1)Change(CorpseEncounterState.Surrender);break;
   case CorpseEncounterState.Resisting:
    SetSpeed(1);WatchTugs(1-ResistanceProgress);
    if(requireRelease||!resistAction.IsPressed()||!FacingCorpse){PullProgress=Mathf.Clamp01(resistanceStartPull+ResistanceProgress*config.resistanceSeconds/Mathf.Max(.1f,config.reachingSeconds));ResistanceProgress=0;Change(PullProgress>=1?CorpseEncounterState.Surrender:CorpseEncounterState.Reaching);break;}
    ResistanceProgress=Mathf.Clamp01(ResistanceProgress+Time.deltaTime/Mathf.Max(.1f,config.resistanceSeconds));if(ResistanceProgress>=1){SuccessfulDefenses++;PullProgress=0;Change(CorpseEncounterState.Retreat);}break;
   case CorpseEncounterState.Retreat:
    SetSpeed(RetreatLength/Mathf.Max(.1f,config.retreatSeconds));
    if(StateElapsed>=config.retreatSeconds&&RetreatFinished()){DisableAnimator();Change(CorpseEncounterState.Dormant);if(leased)director.Release(this);leased=false;RemainingDormant=director.SampleCooldown(config.cooldown);}break;
   case CorpseEncounterState.Surrender:Surrender();break;
  }
  float target=State==CorpseEncounterState.Beckoning?config.maximumCameraDrop*.12f*Mathf.Clamp01(StateElapsed/config.beckoningSeconds):State==CorpseEncounterState.Reaching?config.maximumCameraDrop*Mathf.Lerp(.12f,1,PullProgress):State==CorpseEncounterState.Resisting?config.maximumCameraDrop*Mathf.Lerp(resistanceStartPull,0,ResistanceProgress):State==CorpseEncounterState.Surrender?config.maximumCameraDrop:0;
  CameraDrop=Mathf.MoveTowards(CameraDrop,target,config.cameraRecoverySpeed*Time.deltaTime);
 }
 // 0 .. surrenderSeconds - jumpscareLead: Struggle at 1.4x with strong tugs; then the jumpscare clip and sting, a hard cut
 // to black at its end, a short black hold with the sting ringing, then the lose screen.
 void Surrender()
 {
  float at=Mathf.Max(.2f,config.surrenderSeconds-jumpscareLead);
  if(jumpscareAt<0){SetSpeed(surrenderSpeed);WatchTugs(surrenderTugScale);if(StateElapsed<at)return;
   jumpscareAt=StateElapsed;CrossFade(JumpscareState,.05f);SetSpeed(1);
   if(jumpscareSting){stingSource.PlayOneShot(jumpscareSting,1);JumpscareStings++;}
   if(!AudioListener.pause){AudioListener.pause=true;listenerPaused=true;} // duck everything else: only the sting plays
   fovBase=phases.view.fieldOfView;return;}
  if(cutAt<0){if(StateElapsed-jumpscareAt<JumpscareLength)return;cutAt=StateElapsed;phases.ui.SetFade(1);return;} // hard cut, no fade
  if(StateElapsed-cutAt>=blackHoldSeconds)phases.LoseNight(LoseCause.Corpse);
 }
 // Struggle pulls at tugTimes of every loop; each one is a tug (scaled down as the player wins).
 void WatchTugs(float scale)
 {
  if(!animator||!animator.enabled)return;var info=animator.GetCurrentAnimatorStateInfo(0);if(animator.IsInTransition(0)&&animator.GetNextAnimatorStateInfo(0).shortNameHash==StruggleState)info=animator.GetNextAnimatorStateInfo(0);
  if(info.shortNameHash!=StruggleState){lastStruggleTime=-1;return;}
  float t=(info.normalizedTime%1)*StruggleLength;
  if(lastStruggleTime>=0)foreach(var mark in tugTimes)if(lastStruggleTime<t?(mark>lastStruggleTime&&mark<=t):(mark>lastStruggleTime||mark<=t))Tug(scale);
  lastStruggleTime=t;
 }
 void Tug(float scale)
 {
  Tugs++;tugAt=Time.time;tugScale=Mathf.Max(0,scale);
  if(tugClip){tugSource.transform.position=hand?hand.position:head.position;tugSource.PlayOneShot(tugClip,tugVolume*Mathf.Clamp01(.4f+.6f*scale));}
  var breath=breathOutNext?breathOut:breathIn;breathOutNext=!breathOutNext;if(breath){effortSource.pitch=Random.Range(.9f,1.1f);effortSource.PlayOneShot(breath,effortVolume*Mathf.Clamp01(.5f+.5f*scale));}
 }
 float tugScale=1;
 static float Pulse(float since,float rise,float fall)=>since<0?0:since<rise?since/rise:since<rise+fall?1-Mathf.SmoothStep(0,1,(since-rise)/fall):0;
 void UpdateAudio()
 {
  float dt=Time.deltaTime;bool tense=State==CorpseEncounterState.Reaching||State==CorpseEncounterState.Resisting||State==CorpseEncounterState.Surrender;
  if(heartSource.isPlaying){heartSource.volume=Mathf.MoveTowards(heartSource.volume,tense?heartbeatVolume:0,dt*(tense?heartbeatVolume:heartbeatVolume/1.5f));if(!tense&&heartSource.volume<=0)heartSource.Stop();}
  if(calmSource.isPlaying){float since=Time.time-breakFreeAt;float goal=since<3?calmVolume:0;calmSource.volume=Mathf.MoveTowards(calmSource.volume,goal,dt*calmVolume/(since<3?1:1.5f));if(since>=3&&calmSource.volume<=0)calmSource.Stop();}
  float edge=Pulse(Time.time-tugAt,.05f,.3f)*Mathf.Clamp01(tugScale)*tugVignette;volume.weight=edge;PostProcessingRequests.Set(this,edge>0);
 }
 void FadeIn(AudioSource source,AudioClip clip,float volume){if(!clip||source.isPlaying)return;source.clip=clip;source.volume=0;source.Play();}
 bool RetreatFinished(){if(!animator||!animator.enabled)return true;if(animator.IsInTransition(0))return false;var info=animator.GetCurrentAnimatorStateInfo(0);return info.shortNameHash!=RetreatState||info.normalizedTime>=1;}
 void EnableAnimator(){if(!animator)return;restoreBlend=0;if(!animator.enabled){animator.enabled=true;animator.Rebind();}}
 void DisableAnimator(){if(animator)animator.enabled=false;}
 void SetSpeed(float speed){if(animator&&animator.enabled)animator.speed=speed;}
 void Play(int state){if(!animator)return;EnableAnimator();animator.Play(state,0,0);animator.Update(0);}
 void CrossFade(int state,float seconds,float offset=0){if(!animator)return;EnableAnimator();animator.CrossFadeInFixedTime(state,seconds,0,offset);}
 void LateUpdate()
 {
  if(restoreBlend>0)BlendRest();
  if(!BedAvailable||State==CorpseEncounterState.Dormant||State==CorpseEncounterState.Retreat)return;
  mattress.localPosition=mattressHome+Vector3.down*(config.mattressMotion*(.5f+.5f*Mathf.Sin(Time.time*2)));
 }
 public void ApplyCameraEffect(Transform view)
 {
  if(!BedAvailable)return;var pos=view.position;float minimum=phases.protagonistPillow.bounds.max.y+phases.view.nearClipPlane+.05f;pos.y=Mathf.Max(minimum,pos.y-CameraDrop);view.position=pos;
  var toward=head.position-view.position;float side=Mathf.Sign(Vector3.SignedAngle(view.forward,toward,Vector3.up));var dir=toward.normalized;
  if(State==CorpseEncounterState.Beckoning){float blend=Mathf.Clamp01(StateElapsed/config.beckoningSeconds);view.rotation*=Quaternion.Euler(0,side*config.warningYaw*blend,config.warningRoll*blend);}
  if(State==CorpseEncounterState.Resisting||State==CorpseEncounterState.Surrender)
  {
   // Tremble (grows as the pull's time runs out, fades as the player wins) and the tug jerk toward him.
   float pull=State==CorpseEncounterState.Surrender?1:Mathf.Lerp(resistanceStartPull,0,ResistanceProgress);float shake=trembleDegrees*(1+1.5f*pull)*(State==CorpseEncounterState.Surrender?1.5f:1-.7f*ResistanceProgress);
   float n=Time.time*13;view.rotation*=Quaternion.Euler((Mathf.PerlinNoise(n,.3f)-.5f)*2*shake,(Mathf.PerlinNoise(.7f,n)-.5f)*2*shake,0);
   float jerk=Pulse(Time.time-tugAt,tugInSeconds,tugOutSeconds)*tugScale;view.position+=dir*tugDistance*jerk;view.rotation=Quaternion.AngleAxis(side*tugYaw*jerk,Vector3.up)*view.rotation;
  }
  if(State==CorpseEncounterState.Surrender)
  {
   float drag=Mathf.Clamp01(StateElapsed/Mathf.Max(.2f,config.surrenderSeconds-jumpscareLead));view.rotation=Quaternion.AngleAxis(side*surrenderYaw*Mathf.SmoothStep(0,1,drag),Vector3.up)*view.rotation;
   if(jumpscareAt>=0){float since=StateElapsed-jumpscareAt;if(fovBase>0)phases.view.fieldOfView=fovBase-fovPunch*Mathf.Clamp01(since/fovPunchSeconds);float k=1-Mathf.Clamp01(since/punchShakeSeconds);view.position+=Random.insideUnitSphere*punchShake*k;}
  }
  // Breaking free: a 6 cm shove away from him over 0.1 s, then it settles.
  float shove=Pulse(Time.time-shoveAt,.1f,.5f);if(shove>0)view.position-=dir*breakFreeShove*shove;
 }
 // The scene pose, for retries and reloads. On screen it blends over 0.3 s instead of snapping.
 void RestorePose()
 {
  if(bodyRoot){bodyRoot.localPosition=bodyHome;bodyRoot.localRotation=bodyRotation;}if(mattress)mattress.localPosition=mattressHome;
  DisableAnimator();
  bool moved=false;for(int i=0;i<bones.Length;i++)if(bones[i]&&(bones[i].localPosition!=restPosition[i]||bones[i].localRotation!=restRotation[i])){moved=true;break;}
  if(!moved){restoreBlend=0;return;}
  if(Application.isPlaying&&skins.Any(s=>s&&s.isVisible)){for(int i=0;i<bones.Length;i++)if(bones[i]){blendPosition[i]=bones[i].localPosition;blendRotation[i]=bones[i].localRotation;}restoreBlend=.3f;return;}
  SnapRest();
 }
 void SnapRest(){restoreBlend=0;for(int i=0;i<bones.Length;i++)if(bones[i]){bones[i].localPosition=restPosition[i];bones[i].localRotation=restRotation[i];}}
 void BlendRest(){restoreBlend=Mathf.Max(0,restoreBlend-Time.deltaTime);float k=Mathf.SmoothStep(0,1,1-restoreBlend/.3f);for(int i=0;i<bones.Length;i++)if(bones[i]){bones[i].localPosition=Vector3.Lerp(blendPosition[i],restPosition[i],k);bones[i].localRotation=Quaternion.Slerp(blendRotation[i],restRotation[i],k);}}
 [ContextMenu("Reset corpse encounter")]
 public void ResetEncounter()
 {
  if(director){director.CancelRequest(this);if(leased)director.Release(this);}leased=false;State=CorpseEncounterState.Dormant;StateElapsed=PullProgress=ResistanceProgress=CameraDrop=pullGrace=0;resistAction.Disable();RestorePose();
  if(phases){phases.SetObservationLock(this,false);if(phases.ui)phases.ui.SetFade(0);if(fovBase>0&&phases.view)phases.view.fieldOfView=fovBase;}
  fovBase=jumpscareAt=cutAt=lastStruggleTime=-1;tugAt=shoveAt=breakFreeAt=-9;
  if(listenerPaused){AudioListener.pause=false;listenerPaused=false;}
  if(creakSource)creakSource.Stop();foreach(var s in new[]{heartSource,calmSource,effortSource,tugSource})if(s)s.Stop();
  if(volume)volume.weight=0;PostProcessingRequests.Set(this,false);
 }
}
