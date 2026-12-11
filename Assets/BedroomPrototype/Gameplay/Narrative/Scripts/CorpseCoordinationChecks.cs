#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public sealed class CorpseCoordinationChecks:MonoBehaviour
{
 [Serializable]public class Result{public bool finished,passed;public string error;public List<string> checks=new List<string>();}public Result report=new Result();
 // Fake-outs are disabled so the door always reaches Listening; both settings are restored when the suite finishes.
 bool oldNoFakeOuts,skipIntroWas;
 BedroomPhaseController p;BedroomEncounterDirector d;CorpseEncounterController c;NightEncounterSchedule[] oldSchedules;DoorEncounterConfig[] oldDoor;CorpseEncounterConfig oldConfig;InputSettings oldInput,testInput;Keyboard keyboard;Mouse mouse;
 void Check(bool value,string label){report.checks.Add((value?"PASS: ":"FAIL: ")+label);if(!value)throw new Exception(label);}
 void Key(params Key[] keys){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}IEnumerator Keys(params Key[] keys){Key(keys);yield return null;yield return null;}
 IEnumerator Wait(Func<bool> done,float timeout=12){float end=Time.realtimeSinceStartup+timeout;while(!done()&&Time.realtimeSinceStartup<end)yield return null;if(!done())throw new Exception("Timed out: corpse="+c.State+" door="+d.door.State+" phase="+p.State+" lost to "+p.LastLoseCause+" corpse fails "+c.FailedDefenses+" door fails "+d.door.FailedDefenses);}
 IEnumerator Aim(){p.CaptureCursor();for(int i=0;i<6;i++){var delta=c.head.position-p.view.transform.position;if(Vector3.Angle(p.view.transform.forward,delta)<1)break;var q=Quaternion.LookRotation(delta);InputSystem.QueueDeltaStateEvent(mouse.delta,new Vector2(Mathf.DeltaAngle(p.view.transform.eulerAngles.y,q.eulerAngles.y),-Mathf.DeltaAngle(p.view.transform.eulerAngles.x,q.eulerAngles.x))/p.movement.mouseSensitivity);yield return null;yield return null;}}
 IEnumerator Start(){var opening=FindAnyObjectByType<MorningOpeningController>();if(opening)opening.DebugSkipOpening();p=FindAnyObjectByType<BedroomPhaseController>();d=p.corpse.director;c=p.corpse;bones=c.Bones;scenePos=bones.Select(b=>b.localPosition).ToArray();sceneRot=bones.Select(b=>b.localRotation).ToArray();d.automaticScheduling=false;d.quietInterval=.05f;oldNoFakeOuts=d.disableFakeOuts;d.disableFakeOuts=true;skipIntroWas=p.introductions.debugAutoSkipAllIntroductions;oldSchedules=d.nightSchedules;d.nightSchedules=oldSchedules.Select(Instantiate).ToArray();oldDoor=d.door.nightConfigs;d.door.nightConfigs=oldDoor.Select(Instantiate).ToArray();oldConfig=c.config;c.config=Instantiate(oldConfig);c.config.initialDelay=0;c.config.beckoningSeconds=1.1f;c.config.reachingSeconds=5;c.config.resistanceSeconds=.4f;c.config.retreatSeconds=.2f;foreach(var s in d.nightSchedules){s.initialDelay=.05f;s.opportunityInterval=new Vector2(.1f,.1f);s.recoveryInterval=Vector2.zero;s.forceFirstEncounter=BedroomEncounterKind.None;s.underBedWeight=s.doorWeight=s.windowWeight=0;s.corpseWeight=1;}foreach(var config in d.door.nightConfigs){config.footstepsDuration=config.approachSilence=config.gentleDuration=config.aggressiveDuration=config.silenceAfterBanging=config.handleDuration=config.openingDuration=.1f;config.reactionGrace=.2f;config.listeningDuration=1.2f;config.retreatDuration=.2f;}
 oldInput=InputSystem.settings;testInput=Instantiate(oldInput);testInput.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;testInput.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings=testInput;keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
 var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more=false;object next=null;try{more=stack.Peek().MoveNext();if(more)next=stack.Peek().Current;}catch(Exception ex){report.error=ex.ToString();break;}if(!more){stack.Pop();continue;}if(next is IEnumerator nested){stack.Push(nested);continue;}yield return next;}
 Key();InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);InputSystem.settings=oldInput;Destroy(testInput);foreach(var s in d.nightSchedules)Destroy(s);d.nightSchedules=oldSchedules;foreach(var s in d.door.nightConfigs)Destroy(s);d.door.nightConfigs=oldDoor;Destroy(c.config);c.config=oldConfig;Time.captureFramerate=0;watching=false;d.disableFakeOuts=oldNoFakeOuts;p.introductions.debugAutoSkipAllIntroductions=skipIntroWas;report.finished=true;report.passed=string.IsNullOrEmpty(report.error);System.IO.File.WriteAllText("Temp/BedroomPrototype/Narrative/CoordinationChecks.json",JsonUtility.ToJson(report,true));Debug.Log("Corpse coordination checks: "+report.passed+" "+report.error);}
 IEnumerator Run(){yield return null;yield return null;yield return GlassStages();p.introductions.debugAutoSkipAllIntroductions=true;p.introductions.DebugStartNight(3);p.night.nightDurationSeconds=300;d.underBed.SetEncountersEnabled(false);d.window.SetEncountersEnabled(false);d.door.SetEncountersEnabled(false);d.automaticScheduling=true;d.RestartAutomaticScheduling();yield return Wait(()=>c.State==CorpseEncounterState.Beckoning);Check(d.LastSelected==BedroomEncounterKind.Corpse&&d.SelectionCount>0,"existing director genuinely selects Night 3 corpse from its fourth weighted candidate");d.automaticScheduling=false;c.ResetEncounter();yield return new WaitForSeconds(.1f);
 d.door.SetEncountersEnabled(true);d.CurrentSchedule.corpseWeight=0;d.CurrentSchedule.doorWeight=1;d.CurrentSchedule.allowOverlappingWarnings=true;d.CurrentSchedule.maximumWarningConcurrency=2;Check(c.ForceStartEncounter(),"corpse warning starts before coordinated door encounter");d.automaticScheduling=true;d.RestartAutomaticScheduling();yield return Wait(()=>d.door.State==DoorMonsterState.Listening);d.automaticScheduling=false;yield return Keys(UnityEngine.InputSystem.Key.R);yield return new WaitForSeconds(.65f);Check(c.State==CorpseEncounterState.Beckoning&&c.StateElapsed>=c.config.beckoningSeconds,"corpse mandatory pull waits while door owns listening defense");Check(d.door.breath.IsHolding&&!c.BlocksOtherDefenses,"corpse warning does not interrupt R defense");yield return Wait(()=>d.door.State==DoorMonsterState.Retreat);yield return Keys();yield return Wait(()=>c.State==CorpseEncounterState.Reaching);Check(d.door.State==DoorMonsterState.Dormant&&d.door.SuccessfulDefenses>0,"door defense completes before corpse requires Q");Check(!d.TryBeginDefense(d.underBed),"corpse reservation excludes simultaneous mandatory blanket defense");yield return Aim();yield return Keys(UnityEngine.InputSystem.Key.Q);yield return Wait(()=>c.State==CorpseEncounterState.Retreat);yield return Keys();yield return Wait(()=>c.State==CorpseEncounterState.Dormant);Check(c.SuccessfulDefenses>0&&p.State==BedroomPhase.NightGameplay,"Q successfully counters corpse after coordinated door retreat");Check(d.SelectionBlockedReason(c).StartsWith("cooldown"),"director excludes corpse during its success cooldown");d.door.SetEncountersEnabled(false);d.window.panel.SetOpenAmount(1);yield return new WaitForSeconds(.1f);Check(p.nightExcursion.TryLeaveBed(),"existing window excursion remains available after fourth threat");yield return Wait(()=>p.NightStanding&&!p.IsTransitioning);Check(d.window.panel.TryClose(),"existing manual window close animation starts");Check(!c.ForceStartEncounter(),"corpse cannot begin lethal action during standing window interaction");yield return Wait(()=>!d.window.panel.IsAnimating);Check(!d.window.panel.IsWindowOpen&&d.window.DangerMultiplier==1,"manual closing preserves danger reset");Check(p.nightExcursion.TryReturnToBed(),"bed return remains available after coordinated encounters");yield return Wait(()=>p.CanUseNightActions);Check(p.night.Elapsed>0&&p.night.Running,"encounter coordination never resets or stops the running night clock");yield return Clips();}
 // T20: the Blender clips. Bones are compared with the scene pose captured when the suite started.
 Transform[] bones;Vector3[] scenePos;Quaternion[] sceneRot;bool watching;float worstStep;string worstStepAt="";
 string PoseError(out bool ok){float cm=0,deg=0;string where="";for(int i=0;i<bones.Length;i++){float o=Vector3.Distance(bones[i].localPosition,scenePos[i])*100,a=Quaternion.Angle(bones[i].localRotation,sceneRot[i]);if(o+a>cm+deg){cm=o;deg=a;where=bones[i].name;}}ok=cm<=.5f&&deg<=.5f;return "worst "+cm.ToString("F2")+" cm / "+deg.ToString("F2")+" deg"+(where.Length>0?" ("+where+")":"");}
 void PoseCheck(string label){var text=PoseError(out bool ok);Check(ok,label+" ("+text+")");}
 // T22: a snap is any bone turning (local rotation) more than SnapLimit between two frames. An arm IK flip shows up as 120+ deg;
 // the clips' deliberate hold-then-jerk keys stay under 80 (worst authored: Jumpscare lowerarm_R ~76 deg).
 const float SnapLimit=80;
 struct Step{public float angle;public string bone;public int frame;}
 static void Worse(Dictionary<string,Step> worst,string key,float angle,string bone,int frame){if(!worst.TryGetValue(key,out var s)||angle>s.angle)worst[key]=new Step{angle=angle,bone=bone,frame=frame};}
 static string Describe(KeyValuePair<string,Step> kv)=>kv.Key+" "+kv.Value.angle.ToString("F1")+" deg ("+kv.Value.bone+", f"+kv.Value.frame+")";
 // Authored steps at the clips' 24 fps; Struggle loops, so its last-to-first frame counts too (reported as frame 0).
 static Dictionary<string,Step> AuthoredSteps(){var worst=new Dictionary<string,Step>();foreach(var n in new[]{"Corpse_Beckon","Corpse_Reach","Corpse_Struggle","Corpse_Retreat","Corpse_Jumpscare"}){var clip=UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/BedroomPrototype/Characters/Corpse/Clips/"+n+".anim");int frames=Mathf.RoundToInt(clip.length*24);string key=n.Substring(7);
  foreach(var b in UnityEditor.AnimationUtility.GetCurveBindings(clip).Where(x=>x.propertyName=="m_LocalRotation.w")){var cu="xyzw".Select(ch=>UnityEditor.AnimationUtility.GetEditorCurve(clip,UnityEditor.EditorCurveBinding.FloatCurve(b.path,typeof(Transform),"m_LocalRotation."+ch))).ToArray();Quaternion Q(int f)=>new Quaternion(cu[0].Evaluate(f/24f),cu[1].Evaluate(f/24f),cu[2].Evaluate(f/24f),cu[3].Evaluate(f/24f)).normalized;
   string bone=b.path.Substring(b.path.LastIndexOf('/')+1);if(n=="Corpse_Struggle")Worse(worst,key,Quaternion.Angle(Q(frames),Q(0)),bone,0);for(int f=1;f<=frames;f++)Worse(worst,key,Quaternion.Angle(Q(f-1),Q(f)),bone,f);}}return worst;}
 // In play, at a fixed 30 fps, per encounter state (Beckoning = Beckon, Reaching = Reach, Resisting = Struggle, Retreat); frame counts from the state's start.
 Dictionary<string,Step> playSteps=new Dictionary<string,Step>();
 IEnumerator Watch(){var last=bones.Select(b=>b.localRotation).ToArray();var state=c.State;int frame=0;while(watching){yield return new WaitForEndOfFrame();if(c.State!=state){state=c.State;frame=0;}frame++;for(int i=0;i<bones.Length;i++){float a=Quaternion.Angle(last[i],bones[i].localRotation);Worse(playSteps,state.ToString(),a,bones[i].name,frame);if(a>worstStep){worstStep=a;worstStepAt=bones[i].name+" in "+state;}last[i]=bones[i].localRotation;}}}
 IEnumerator GlassStages()
 {
  Check(c.animator&&!c.AnimatorRunning&&bones.Length==71,"CorpseGlass has the Night 3 Animator, switched off, over the 71 bones");
  for(int day=1;day<=2;day++){p.DebugBeginMorning(day);c.reveal.ResetForNight(day);yield return null;yield return null;Check(!c.AnimatorRunning,"Day "+day+" glass stage: the Animator stays off");PoseCheck("Day "+day+" glass stage: the bones keep the scene pose");}
  p.DebugBeginMorning(3);yield return null;p.facePry.DebugRemoveAllGlass();yield return new WaitForSeconds(.5f);Check(!c.AnimatorRunning,"Day 3 pry: the Animator stays off");PoseCheck("Day 3 pry: the bones keep the scene pose");
 }
 IEnumerator Clips()
 {
  d.door.SetEncountersEnabled(false);d.window.SetEncountersEnabled(false);d.underBed.SetEncountersEnabled(false);d.automaticScheduling=false;c.ResetEncounter();yield return new WaitForSeconds(.4f);
  // Real timings for the clip run, and a fixed 30 fps so a frame-to-frame step means the same thing on any machine.
  c.config.beckoningSeconds=oldConfig.beckoningSeconds;c.config.reachingSeconds=oldConfig.reachingSeconds;c.config.resistanceSeconds=oldConfig.resistanceSeconds;c.config.retreatSeconds=oldConfig.retreatSeconds;Time.captureFramerate=30;
  Check(c.State==CorpseEncounterState.Dormant&&!c.AnimatorRunning,"Night 3 before the encounter: Dormant, Animator off");PoseCheck("at Dormant the bones are at the scene pose");
  Check(c.ForceStartEncounter(),"the corpse encounter starts");Check(c.AnimatorRunning,"Beckon switches the Animator on");PoseCheck("at Beckon time 0 the bones are at the scene pose");
  var authored=AuthoredSteps();report.checks.Add("NOTE: worst authored step per clip (24 fps): "+string.Join("; ",authored.Select(Describe)));
  foreach(var kv in authored)Check(kv.Value.angle<=SnapLimit,"no flips in "+kv.Key+": every authored step is at most "+SnapLimit+" deg ("+Describe(kv)+")");
  playSteps.Clear();worstStep=0;watching=true;StartCoroutine(Watch());int tugs=c.Tugs;
  yield return Wait(()=>c.State==CorpseEncounterState.Reaching,oldConfig.beckoningSeconds+5);yield return new WaitForSeconds(oldConfig.reachingSeconds*.6f);
  yield return Aim();yield return Keys(UnityEngine.InputSystem.Key.Q);yield return Wait(()=>c.State==CorpseEncounterState.Resisting,3);
  yield return Wait(()=>c.State==CorpseEncounterState.Retreat,oldConfig.resistanceSeconds+5);yield return Keys();
  Check(c.Tugs>tugs,"tugs fire on Struggle's pulls while resisting ("+(c.Tugs-tugs)+")");
  yield return Wait(()=>c.State==CorpseEncounterState.Dormant,oldConfig.retreatSeconds+5);yield return null;watching=false;
  report.checks.Add("NOTE: worst step per state in play (30 fps): "+string.Join("; ",playSteps.Select(Describe)));
  Check(worstStep<=SnapLimit,"no snaps in play: no bone turns more than "+SnapLimit+" deg between two frames (worst "+worstStep.ToString("F1")+" deg, "+worstStepAt+")");
  Check(!c.AnimatorRunning,"after Retreat the Animator is off");PoseCheck("after Retreat the bones are back at the scene pose");
  Time.captureFramerate=0;
  // Surrender: no Q. The lose screen within 3 s, one jumpscare sting.
  c.config.beckoningSeconds=1.1f;c.config.reachingSeconds=1;int stings=c.JumpscareStings;
  float ready=Time.realtimeSinceStartup;while(!c.ForceStartEncounter()&&Time.realtimeSinceStartup-ready<30)yield return null; // the director rests between encounters
  Check(c.State==CorpseEncounterState.Beckoning,"the corpse encounter starts again for Surrender (after "+(Time.realtimeSinceStartup-ready).ToString("F1")+" s, "+d.SelectionBlockedReason(c)+")");yield return Wait(()=>c.State==CorpseEncounterState.Surrender,10);float start=Time.time;
  yield return Wait(()=>p.State==BedroomPhase.NightLost,6);float took=Time.time-start;
  report.checks.Add("NOTE: Surrender to the lose screen took "+took.ToString("F2")+" s");
  Check(took<=3,"Surrender reaches the lose screen within 3 s ("+took.ToString("F2")+" s)");
  Check(c.JumpscareStings==stings+1,"the jumpscare sting plays once ("+(c.JumpscareStings-stings)+")");
  Check(!AudioListener.pause&&!c.AnimatorRunning,"after the loss the other sounds are back (listener unpaused) and the Animator is off");
 }
}
#endif
