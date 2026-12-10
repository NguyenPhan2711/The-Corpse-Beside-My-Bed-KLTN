using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
public sealed class NarrativeDebugHUD:MonoBehaviour
{
 public BedroomPhaseController phases;public NightIntroductionController introductions;public CorpseEncounterController corpse;public BedroomEncounterDirector director;public GameObject panel;public TMP_Text stateText,corpseCue;
 public InputAction toggle=new InputAction("Narrative debug",InputActionType.Button,"<Keyboard>/f6");
 // F7 = Skip night (developer mode): during the night or its introduction, a win as if the clock reached 6 AM.
 public InputAction skipNight=new InputAction("Skip night",InputActionType.Button,"<Keyboard>/f7");public bool Visible{get;private set;}
 void Awake(){panel.SetActive(false);}void OnEnable(){toggle.Enable();skipNight.Enable();}void OnDisable(){toggle.Disable();skipNight.Disable();DevMode.SetOverlay(this,false);if(phases)phases.SetObservationLock(this,false);}void OnDestroy(){toggle.Dispose();skipNight.Dispose();}
 void Update(){if(GamePause.IsPaused)return;bool allowed=DevMode.Enabled;if(allowed&&skipNight.WasPressedThisFrame()&&phases.DebugSkipNight()){if(Visible)CloseForAction();return;}if(!allowed&&Visible){Visible=false;phases.CaptureCursor();}if(allowed&&toggle.WasPressedThisFrame()){Visible=!Visible;if(Visible)phases.ReleaseCursor();else phases.CaptureCursor();}panel.SetActive(allowed&&Visible);phases.SetObservationLock(this,allowed&&Visible);DevMode.SetOverlay(this,allowed&&Visible);if(allowed&&Visible)stateText.text="NARRATIVE DEBUG [F6] | F7 skip night\nPhase: "+phases.State+" | Night "+phases.tasks.CurrentDay+"\nDirector paused: "+director.IsPaused+" | next pick "+director.RemainingOpportunity.ToString("F1")+"s\nShuffle bag: "+director.ShuffleBagContents+"\nDialogue: "+(phases.ui.CurrentDialogue?phases.ui.CurrentDialogue.sequenceId:"none")+" line "+phases.ui.DialogueLineIndex+" | event busy "+phases.ui.DialogueBusy+"\nGlass complete: "+introductions.reveal.Finished+" | same skeleton: "+introductions.reveal.SharedSkeleton+"\nCorpse: "+corpse.State+" | paused "+corpse.IsPaused+"\nPull "+corpse.PullProgress.ToString("F2")+" | Q "+corpse.ResistanceProgress.ToString("F2")+"\nFacing "+corpse.FacingCorpse+" | release Q "+corpse.RequiresRelease+"\nCooldown "+corpse.RemainingDormant.ToString("F1")+"s";}
 void CloseForAction(){Visible=false;panel.SetActive(false);DevMode.SetOverlay(this,false);phases.SetObservationLock(this,false);phases.CaptureCursor();}
 public void StartNight1(){CloseForAction();introductions.DebugStartNight(1);}public void StartNight2(){CloseForAction();introductions.DebugStartNight(2);}public void StartNight3(){CloseForAction();introductions.DebugStartNight(3);}public void SkipIntro(){CloseForAction();introductions.DebugSkipIntroduction();}public void RevealGlass(){CloseForAction();introductions.DebugForceReveal();}public void ForceCorpse(){CloseForAction();corpse.ForceStartEncounter();}public void ResetCorpse()=>corpse.ResetEncounter();public void Day2GiveAllPieces(){CloseForAction();phases.tornDrawing.DebugGiveAllPieces();}public void Day2CompletePuzzle(){CloseForAction();phases.tornDrawing.DebugCompletePuzzle();}public void Day3RemoveGlass(){CloseForAction();phases.facePry.DebugRemoveAllGlass();}public void JumpToEnding(){CloseForAction();phases.DebugJumpToEnding();}
 public void SkipNight(){CloseForAction();phases.DebugSkipNight();}public void MorningDay2(){CloseForAction();phases.DebugBeginMorning(2);}public void MorningDay3(){CloseForAction();phases.DebugBeginMorning(3);}
}



