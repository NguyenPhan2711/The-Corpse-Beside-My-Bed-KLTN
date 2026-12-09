using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
[Serializable]public sealed class DialogueEventBinding { public string id; public UnityEngine.Events.UnityEvent action=new UnityEngine.Events.UnityEvent(); }
[Serializable]public sealed class DialogueSpeakerStyle {public string id,displayName;public Color nameColor=PixelUi.TextColor,textColor=PixelUi.TextColor;[Tooltip("Inner thoughts: no speaker name, centred text on a lighter strip without rules.")]public bool hideName;}
// Dialogue box in the PS1/PS2 pixel style (PixelUi): bottom of the screen, black ~80% with a 1 px rule on the top and
// bottom edges, the speaker name in its colour, text typed letter by letter, a blinking down-triangle once the line is
// finished, and replies listed inside the box with the "> " selection (PixelMenu).
public sealed partial class BedroomGameUI
{
 public GameObject dialoguePanel;public TMP_Text dialogueSpeaker,dialogueText;public Transform dialogueChoiceRoot;
 [Tooltip("Blinking down-triangle shown once a line is fully typed.")]public GameObject dialogueContinue;
 [Tooltip("The box's 1 px top and bottom rules (hidden for inner thoughts).")]public GameObject[] dialogueRules=Array.Empty<GameObject>();
 public DialogueSpeakerStyle[] speakers={new DialogueSpeakerStyle{id="TheTruth",displayName="THE TRUTH",nameColor=PixelUi.TruthName},new DialogueSpeakerStyle{id="Mom",displayName="MOM",nameColor=PixelUi.MomName},new DialogueSpeakerStyle{id="Protagonist",displayName="ME",nameColor=PixelUi.MeName},new DialogueSpeakerStyle{id="Narration",displayName="NARRATION",nameColor=PixelUi.Dim},new DialogueSpeakerStyle{id="Thought",displayName="",textColor=PixelUi.Thought,hideName=true}};
 PixelMenu dialogueChoices;
 [Min(0)]public float defaultCharactersPerSecond=35;[Min(.01f)]public float minimumAdvanceInterval=.1f;
 public DialogueEventBinding[] eventBindings=Array.Empty<DialogueEventBinding>();
 public InputAction dialogueAdvance=CreateAdvance();public UnityEngine.Events.UnityEvent<string> dialogueEvent=new UnityEngine.Events.UnityEvent<string>();
 public bool DialogueActive{get;private set;}public bool DialogueBusy{get;private set;}public bool DialogueTyping{get;private set;}public int DialogueLineIndex{get;private set;}=-1;
 public DialogueSequence CurrentDialogue{get;private set;}public bool DialogueAllowsLook=>DialogueActive&&CurrentDialogue&&CurrentDialogue.allowLook&&!DialogueBusy;
 public Transform ActiveButtonRoot=>DialogueActive?dialogueChoiceRoot:LaptopOpen?laptop.ReplyButtonRoot:pauseMenu&&pauseMenu.IsOpen?pauseMenu.ButtonRoot:nightScreens&&nightScreens.IsShowing?nightScreens.ButtonRoot:buttonRoot;
 public bool GameplayInputSuppressed=>DialogueActive||Time.frameCount<=releaseInputFrame;
 Func<string,IEnumerator> eventHandler;Action completed;Action<int,int> choiceHandler;bool restoreMovement;CursorLockMode previousCursor;bool previousCursorVisible;BedroomPhase previousPhase;int openedFrame,advancedFrame=-1,releaseInputFrame=-1,characterCount;float revealCount,revealSpeed,nextAdvance,autoAdvanceAt=-1;Coroutine blockingEvent;IEnumerator blockingRoutine;Action blockingContinuation;bool skipping;
 static InputAction CreateAdvance(){var action=new InputAction("Dialogue advance",InputActionType.Button,"<Mouse>/leftButton");action.AddBinding("<Keyboard>/enter");return action;}
 void InitializeDialogue(){if(dialoguePanel)dialoguePanel.SetActive(false);}
 void OnEnable(){dialogueAdvance.Enable();}
 void OnDisable(){dialogueAdvance.Disable();CancelDialogue();}
 void OnDestroy(){dialogueAdvance.Dispose();}
 void UpdateDialogue()
 {
  if(!DialogueActive)return;
  UpdateContinue();
  if(DialogueTyping){revealCount+=GamePause.UnscaledDeltaTime*revealSpeed;dialogueText.maxVisibleCharacters=Mathf.Min(characterCount,Mathf.FloorToInt(revealCount));if(dialogueText.maxVisibleCharacters>=characterCount){DialogueTyping=false;UpdateContinue();ScheduleAutoAdvance();}}
  if(autoAdvanceAt>=0&&!DialogueTyping&&!DialogueBusy&&!HasChoices&&!phases.IsObservationLocked&&GamePause.UnscaledTime>=autoAdvanceAt){autoAdvanceAt=-1;advancedFrame=Time.frameCount;nextAdvance=GamePause.UnscaledTime+minimumAdvanceInterval;FinishDialogueLine();return;}
  if(!DialogueBusy&&!phases.IsObservationLocked&&Time.frameCount>openedFrame&&dialogueAdvance.WasPressedThisFrame())AdvanceDialogue();
 }
 void ScheduleAutoAdvance(){autoAdvanceAt=CurrentDialogue&&CurrentDialogue.autoAdvanceSeconds>0&&!HasChoices?GamePause.UnscaledTime+CurrentDialogue.autoAdvanceSeconds:-1;}
 // The triangle blinks (0.6 s on, 0.4 s off) once the line is finished and there is nothing to choose.
 void UpdateContinue(){if(!dialogueContinue)return;bool show=DialogueActive&&!DialogueBusy&&!DialogueTyping&&!HasChoices&&Mathf.Repeat(GamePause.UnscaledTime,1f)<.6f;if(dialogueContinue.activeSelf!=show)dialogueContinue.SetActive(show);}
 bool HasChoices=>CurrentDialogue&&DialogueLineIndex>=0&&DialogueLineIndex<CurrentDialogue.lines.Length&&CurrentDialogue.lines[DialogueLineIndex].choices!=null&&CurrentDialogue.lines[DialogueLineIndex].choices.Length>0;
 public bool TryShowDialogue(DialogueSequence sequence,Action onComplete=null,Func<string,IEnumerator> handler=null,Action<int,int> onChoice=null)
 {
  if(!sequence||DialogueActive||modalPanel.activeSelf||LaptopOpen||!dialoguePanel)return false;
  CurrentDialogue=sequence;completed=onComplete;eventHandler=handler;choiceHandler=onChoice;DialogueActive=true;DialogueBusy=false;openedFrame=Time.frameCount;nextAdvance=GamePause.UnscaledTime+minimumAdvanceInterval;
  previousPhase=phases.State;restoreMovement=sequence.blockMovement&&phases.movement.enabled;previousCursor=Cursor.lockState;previousCursorVisible=Cursor.visible;
  if(restoreMovement)phases.movement.enabled=false;
  if(sequence.allowLook)phases.CaptureCursor();else phases.ReleaseCursor();
  DialogueLineIndex=-1;NextDialogueLine();return true;
 }
 public bool AdvanceDialogue()
 {
  if(!DialogueActive||DialogueBusy||Time.frameCount<=openedFrame||advancedFrame==Time.frameCount||GamePause.UnscaledTime<nextAdvance)return false;
  advancedFrame=Time.frameCount;nextAdvance=GamePause.UnscaledTime+minimumAdvanceInterval;
  if(DialogueTyping){dialogueText.maxVisibleCharacters=int.MaxValue;DialogueTyping=false;UpdateContinue();ScheduleAutoAdvance();return true;}
  if(HasChoices)return false;
  FinishDialogueLine();return true;
 }
 void NextDialogueLine()
 {
  ClearDialogueChoices();DialogueLineIndex++;
  while(DialogueLineIndex<CurrentDialogue.lines.Length&&CurrentDialogue.lines[DialogueLineIndex].condition!=null&&!CurrentDialogue.lines[DialogueLineIndex].condition.Matches(tasks,phases))DialogueLineIndex++;
  if(DialogueLineIndex>=CurrentDialogue.lines.Length){EndDialogue(true);return;}
  var line=CurrentDialogue.lines[DialogueLineIndex];
  if(!line.eventAfterLine&&!string.IsNullOrEmpty(line.eventId)){RunDialogueEvent(line,PresentDialogueLine);return;}
  PresentDialogueLine();
 }
 void PresentDialogueLine()
 {
  if(!DialogueActive)return;var line=CurrentDialogue.lines[DialogueLineIndex];
  if(skipping){if(line.choices!=null&&line.choices.Length>0)TakeChoice(line,0);FinishDialogueLine();return;}
  dialoguePanel.SetActive(!GameSettings.SkipStoryScenes); // with Story scenes: Skip, StorySkip ends it next frame; the box never shows
  var style=speakers.FirstOrDefault(s=>s.id==line.speaker);bool thought=style!=null&&style.hideName;
  dialogueSpeaker.text=thought?"":GameText.Get(GameText.GameUI,"speaker."+line.speaker,style!=null?style.displayName:line.speaker);dialogueSpeaker.color=style!=null?style.nameColor:PixelUi.TextColor;dialogueText.color=style!=null?style.textColor:PixelUi.TextColor;
  dialogueText.alignment=thought?TextAlignmentOptions.Top:TextAlignmentOptions.TopLeft;var fill=dialoguePanel.GetComponent<UnityEngine.UI.Image>();if(fill)fill.color=thought?PixelUi.ThoughtFill:PixelUi.BoxFill;foreach(var rule in dialogueRules)if(rule)rule.SetActive(!thought);
  dialogueText.text=line.Text;dialogueText.ForceMeshUpdate();characterCount=dialogueText.textInfo.characterCount;revealCount=0;revealSpeed=line.charactersPerSecond<0?defaultCharactersPerSecond:line.charactersPerSecond;DialogueTyping=revealSpeed>0;dialogueText.maxVisibleCharacters=DialogueTyping?0:int.MaxValue;
  dialogueChoices=null;
  if(line.choices!=null&&line.choices.Length>0)
  {
   var holder=(RectTransform)new GameObject("Choices",typeof(RectTransform)).transform;holder.SetParent(dialogueChoiceRoot,false);holder.anchorMin=new Vector2(0,1);holder.anchorMax=Vector2.one;holder.pivot=new Vector2(0,1);holder.anchoredPosition=Vector2.zero;holder.sizeDelta=Vector2.zero;
   dialogueChoices=PixelMenu.Create(holder,dialogueText.font,PixelUi.BodyLine);
   for(int i=0;i<line.choices.Length;i++){int index=i;var choice=line.choices[i];dialogueChoices.Add("DialogueReply"+i,()=>choice.Text,()=>SelectDialogueChoice(index));}
  }
  LayoutDialogue(thought);UpdateContinue();autoAdvanceAt=-1;if(!DialogueTyping)ScheduleAutoAdvance();
 }
 // Stacks name, text and replies from the top of the box (8 px side padding) and sizes the box to fit, growing upwards.
 // Inner thoughts get a plain strip with the text centred and more air above and below.
 void LayoutDialogue(bool thought)
 {
  // Body text is 16 (an 18-unit line box); the box keeps 12 units of padding on every side.
  var box=(RectTransform)dialoguePanel.transform;float y=thought?18:10,line=PixelUi.BodyLineHeight;
  dialogueSpeaker.gameObject.SetActive(!thought);
  if(!thought){DialogueRow(dialogueSpeaker.rectTransform,y,line);y+=line+6;}
  float width=box.rect.width-DialoguePadding*2,textHeight=Mathf.Max(line,Mathf.Ceil(dialogueText.GetPreferredValues(dialogueText.text,width,0).y));
  DialogueRow(dialogueText.rectTransform,y,textHeight);y+=textHeight;
  var choiceRoot=(RectTransform)dialogueChoiceRoot;
  if(dialogueChoices){y+=10;DialogueRow(choiceRoot,y,dialogueChoices.Height);dialogueChoices.Refresh();y+=dialogueChoices.Height-(PixelUi.BodyLine-line);}
  else DialogueRow(choiceRoot,y,0);
  y+=thought?18:14;
  box.sizeDelta=new Vector2(box.sizeDelta.x,Mathf.Max(thought?0:84,y));
 }
 const float DialoguePadding=12;
 static void DialogueRow(RectTransform rt,float top,float height){rt.anchorMin=new Vector2(0,1);rt.anchorMax=Vector2.one;rt.pivot=new Vector2(.5f,1);rt.anchoredPosition=new Vector2(0,-top);rt.sizeDelta=new Vector2(-DialoguePadding*2,height);}
 public bool SelectDialogueChoice(int index)
 {
  if(!DialogueActive||DialogueBusy||!HasChoices)return false;var line=CurrentDialogue.lines[DialogueLineIndex];if(index<0||index>=line.choices.Length)return false;
  // Choices may be selected without waiting for typewriter; selecting is an explicit reply, never an accidental advance.
  advancedFrame=Time.frameCount;nextAdvance=GamePause.UnscaledTime+minimumAdvanceInterval;TakeChoice(line,index);FinishDialogueLine();return true;
 }
 void TakeChoice(DialogueLine line,int index){var choice=line.choices[index];if(!string.IsNullOrEmpty(choice.flagId))tasks.SetStoryFlag(choice.flagId,choice.flagValue);choiceHandler?.Invoke(DialogueLineIndex,index);}
 void FinishDialogueLine(){var line=CurrentDialogue.lines[DialogueLineIndex];if(line.eventAfterLine&&!string.IsNullOrEmpty(line.eventId))RunDialogueEvent(line,NextDialogueLine);else NextDialogueLine();}
 void RunDialogueEvent(DialogueLine line,Action continuation)
 {
  foreach(var binding in eventBindings)if(binding.id==line.eventId)binding.action.Invoke();dialogueEvent.Invoke(line.eventId);var routine=eventHandler?.Invoke(line.eventId);
  if(routine==null){continuation();return;}
  if(skipping){Drain(routine);continuation();return;} // the effect still happens, its animation is jumped to the end
  if(!line.pauseForAnimation){StartCoroutine(routine);continuation();return;}
  DialogueBusy=true;DialogueTyping=false;if(line.hideDuringEvent)dialoguePanel.SetActive(false);UpdateContinue();blockingRoutine=routine;blockingContinuation=continuation;blockingEvent=StartCoroutine(EventThen(routine,continuation));
 }
 IEnumerator EventThen(IEnumerator routine,Action continuation){yield return routine;blockingEvent=null;blockingRoutine=null;blockingContinuation=null;if(!DialogueActive)yield break;DialogueBusy=false;continuation();}
 void ClearDialogueChoices(){dialogueChoices=null;if(!dialogueChoiceRoot)return;foreach(Transform t in dialogueChoiceRoot){t.gameObject.SetActive(false);Destroy(t.gameObject);}}
 public void CancelDialogue(){if(DialogueActive)EndDialogue(false);}
 void EndDialogue(bool invokeCompletion)
 {
  if(!DialogueActive)return;StopAllCoroutines();blockingEvent=null;blockingRoutine=null;blockingContinuation=null;skipping=false;var callback=completed;completed=null;eventHandler=null;choiceHandler=null;DialogueActive=DialogueBusy=DialogueTyping=false;autoAdvanceAt=-1;if(dialoguePanel)dialoguePanel.SetActive(false);ClearDialogueChoices();releaseInputFrame=Time.frameCount+1;
  if(restoreMovement&&phases.State==previousPhase&&!phases.IsTransitioning)phases.movement.enabled=true;restoreMovement=false;
  Cursor.lockState=previousCursor;Cursor.visible=previousCursorVisible;var previousDialogue=CurrentDialogue;CurrentDialogue=null;DialogueLineIndex=-1;if(previousDialogue&&(previousDialogue.hideFlags&HideFlags.DontSave)!=0)Destroy(previousDialogue);if(invokeCompletion)callback?.Invoke();
 }
 public bool OpenNarrative(DialogueSequence sequence)=>TryShowDialogue(sequence);
 // Finishes the open sequence at once (Hold [Tab], or Story scenes: Skip): every reply line takes its first reply (flag and
 // choiceHandler as normal), every event still runs with its animation jumped to the end, then `completed` is called once.
 public bool SkipDialogue()
 {
  if(!DialogueActive)return false;skipping=true;
  try
  {
   if(blockingEvent!=null){StopCoroutine(blockingEvent);blockingEvent=null;DialogueBusy=false;var routine=blockingRoutine;var next=blockingContinuation;blockingRoutine=null;blockingContinuation=null;if(routine!=null)Drain(routine);next?.Invoke();}
   else if(DialogueLineIndex>=0&&DialogueLineIndex<CurrentDialogue.lines.Length)PresentDialogueLine();
   else NextDialogueLine();
  }
  finally{skipping=false;}
  return true;
 }
 // Runs an event's animation to its last frame in one go (nested routines included; waits are passed over).
 static void Drain(IEnumerator routine)
 {
  var stack=new System.Collections.Generic.Stack<IEnumerator>();stack.Push(routine);int guard=0;
  try{while(stack.Count>0&&guard++<100000){var top=stack.Peek();if(!top.MoveNext()){stack.Pop();continue;}if(top.Current is IEnumerator inner)stack.Push(inner);}}
  catch(Exception e){Debug.LogException(e);}
  if(stack.Count>0)Debug.LogWarning("[Dialogue] A skipped event animation did not finish within its step limit.");
 }
}



