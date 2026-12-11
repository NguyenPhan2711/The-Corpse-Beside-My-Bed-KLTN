using System.Collections;
using UnityEngine;
public sealed class NightIntroductionController:MonoBehaviour
{
 public BedroomPhaseController phases;public CorpseGlassReveal reveal;public DialogueSequence[] introductions;
 [Min(0)]public float pauseBeforeGameplay=.5f;public bool skipSeenAutomaticallyOnRetry;
 [Tooltip("Old 'already seen' skip line. Unused: Hold [Tab] (StorySkip) skips any introduction now.")]public TMPro.TMP_Text skipLabel;
 [SerializeField]bool[] seen=new bool[3];public bool IsIntroducing=>phases.State==BedroomPhase.NightIntroduction;public bool Seen=>seen[Mathf.Clamp(phases.tasks.CurrentDay-1,0,2)];
 // Any introduction can be skipped (Hold [Tab] finishes its dialogue, whose completion starts the night).
 public bool CanSkip=>IsIntroducing&&!Finishing;public bool Finishing{get;private set;}
 [System.NonSerialized]public bool debugAutoSkipAllIntroductions;
 void OnEnable(){if(skipLabel)skipLabel.gameObject.SetActive(false);}void OnDisable(){CancelIntroduction();}
 public void BeginIntroduction(bool retry=false)
 {
  CancelIntroduction();reveal.ResetForNight(phases.tasks.CurrentDay);Finishing=false;int index=Mathf.Clamp(phases.tasks.CurrentDay-1,0,introductions.Length-1);
  if(debugAutoSkipAllIntroductions&&(Application.isEditor||Debug.isDebugBuild)){if(phases.tasks.CurrentDay==3)reveal.ApplyCompleted();seen[Mathf.Clamp(phases.tasks.CurrentDay-1,0,2)]=true;phases.BeginNightGameplay();return;}
  if(retry&&skipSeenAutomaticallyOnRetry&&Seen){FinishIntroduction();return;}
  if(!phases.ui.TryShowDialogue(introductions[index],FinishIntroduction))Debug.LogError("Night introduction could not open: another modal or dialogue owns input.");
 }
 public void SkipIntroduction(){if(!CanSkip)return;FinishIntroduction();}
 // Developer Skip night: gameplay starts this frame (no pause), as the skipped introduction would leave it.
 public void DebugSkipToGameplay(){if(DevMode.Allowed)SkipToGameplay();}
 // Also Chapters > Night N: the night starts right after its introduction, as if it had been watched.
 public void SkipToGameplay(){if(!IsIntroducing)return;CancelIntroduction();if(phases.tasks.CurrentDay==3)reveal.ApplyCompleted();seen[Mathf.Clamp(phases.tasks.CurrentDay-1,0,2)]=true;phases.BeginNightGameplay();}
 public void DebugSkipIntroduction(){if((Application.isEditor||Debug.isDebugBuild)&&IsIntroducing)FinishIntroduction();}
 public void FinishIntroduction()
 {
  if(!IsIntroducing||Finishing)return;Finishing=true;phases.ui.CancelDialogue();if(phases.tasks.CurrentDay==3)reveal.ApplyCompleted();phases.SetNarrativeFocus(null,0);seen[Mathf.Clamp(phases.tasks.CurrentDay-1,0,2)]=true;StartCoroutine(BeginGameplay());
 }
 IEnumerator BeginGameplay(){yield return GamePause.WaitRealtime(pauseBeforeGameplay);if(IsIntroducing)phases.BeginNightGameplay();Finishing=false;}
 public void CancelIntroduction(){StopAllCoroutines();if(phases&&phases.ui)phases.ui.CancelDialogue();if(phases)phases.SetNarrativeFocus(null,0);Finishing=false;if(skipLabel)skipLabel.gameObject.SetActive(false);}
 public void DebugStartNight(int day){if(Application.isEditor||Debug.isDebugBuild)phases.DebugBeginIntroduction(day);}
 public void DebugForceReveal(){if(Application.isEditor||Debug.isDebugBuild)reveal.ApplyCompleted();}
}


