using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

public sealed class MorningTaskManager : MonoBehaviour
{
    [Serializable] public class Choice { public int day; public string source, entry, reply; }
    [Serializable] public class ChatProgress
    {
        public string contactId;
        [Tooltip("Choice index picked at each step, in order.")] public List<int> picks = new List<int>();
        public bool opened, finished, leftOnRead;
    }
    [Serializable] public class DayProgress
    {
        public int day;
        public List<string> completedObjectives = new List<string>();
        [FormerlySerializedAs("repliedMessages"), Tooltip("Contact ids of chats that are finished (replied through or left on read).")] public List<string> finishedChats = new List<string>();
        public List<ChatProgress> chats = new List<ChatProgress>();
        public int conversationStep;
    }
    public MorningContent content;
    [SerializeField] int currentDay = 1;
    [SerializeField] List<DayProgress> progress = new List<DayProgress>();
    [SerializeField] List<Choice> choices = new List<Choice>();
    [Serializable] public sealed class StoryFlag { public string id; public bool value; }
    [SerializeField] List<StoryFlag> storyFlags = new List<StoryFlag>();
    [Serializable] public sealed class StoryValue { public string id, value; }
    [Tooltip("Text story values, e.g. D1_MOM = replied_fine. Later steps overwrite earlier ones.")]
    [SerializeField] List<StoryValue> storyValues = new List<StoryValue>();
    public bool GetStoryFlag(string id) => storyFlags.Any(f => f.id == id && f.value);
    public void SetStoryFlag(string id, bool value) { var flag=storyFlags.Find(f=>f.id==id); if(flag==null){flag=new StoryFlag{id=id};storyFlags.Add(flag);} flag.value=value; Changed?.Invoke(); }
    public void SetStoryFlagTrue(string id) => SetStoryFlag(id,true);
    public void SetStoryFlagFalse(string id) => SetStoryFlag(id,false);
    public string GetStoryValue(string id) => storyValues.Find(v => v.id == id)?.value ?? "";
    public void SetStoryValue(string id, string value) { if (string.IsNullOrEmpty(id)) return; var v = storyValues.Find(x => x.id == id); if (v == null) { v = new StoryValue { id = id }; storyValues.Add(v); } v.value = value; Changed?.Invoke(); }
    public void DebugSetDay(int day) { if(!(Application.isEditor||Debug.isDebugBuild))return;SetDay(day); }
    // Chapters (and the developer jumps above): the current day without playing up to it.
    public void SetDay(int day) { currentDay=Mathf.Clamp(day,1,Mathf.Min(3,content.days.Length));var unused=Current;Changed?.Invoke(); }
    // Chapters: days 1..lastDay as a player who skipped them would leave them (StorySkip: first replies in every chat and
    // talk with The Truth, every required objective done). The current day stays where it was.
    public void CompleteDaysAsSkipped(int lastDay)
    {
        int keep = currentDay;
        for (int d = 1; d <= Mathf.Min(lastDay, 3, content.days.Length); d++)
        {
            currentDay = d; FinishChatsWithFirstReply();
            while (Current.conversationStep < Definition.conversation.Length && ReplyToTruth(0)) { }
            foreach (var o in Definition.objectives) if (o.required) CompleteObjective(o.id);
        }
        currentDay = keep; var unused = Current; Changed?.Invoke();
    }
    public event Action Changed;
    public int CurrentDay => currentDay;
    public IReadOnlyList<Choice> Choices => choices;
    public MorningContent.Day Definition => content.days[Mathf.Clamp(currentDay - 1, 0, content.days.Length - 1)];
    public DayProgress Current
    {
        get { var p = progress.Find(x => x.day == currentDay); if (p == null) { p = new DayProgress { day = currentDay }; progress.Add(p); } return p; }
    }
    public bool BedUnlocked => Definition.objectives.Where(o => o.required).All(o => IsComplete(o.id));
    // The Truth talks once the required objectives listed before it are done (Day 1: the messages, Day 2: the drawing;
    // Day 3 lists the face glass after it, so the talks come first).
    public bool TruthUnlocked => Definition.objectives.TakeWhile(o => o.id != Definition.truthObjectiveId).Where(o => o.required).All(o => IsComplete(o.id));
    public bool IsComplete(string id) => Current.completedObjectives.Contains(id);
    public void CompleteObjective(string id)
    {
        if (!Definition.objectives.Any(o => o.id == id) || IsComplete(id)) return;
        Current.completedObjectives.Add(id); Changed?.Invoke();
    }

    // ---------------- Laptop chat ----------------
    public ChatProgress Chat(string contactId)
    {
        var c = Current.chats.Find(x => x.contactId == contactId);
        if (c == null) { c = new ChatProgress { contactId = contactId }; Current.chats.Add(c); }
        return c;
    }
    public bool IsChatFinished(string contactId) => Current.finishedChats.Contains(contactId);
    public bool AllChatsFinished => Definition.chats.All(t => IsChatFinished(t.contactId));
    public int RemainingChatSteps => Definition.chats.Where(t => !IsChatFinished(t.contactId)).Sum(t => t.steps.Length - Chat(t.contactId).picks.Count);
    // The step waiting for the player's reply, or null when the thread is finished.
    public MorningContent.ChatStep PendingStep(string contactId)
    {
        var thread = Definition.Chat(contactId); if (thread == null || IsChatFinished(contactId)) return null;
        int step = Chat(contactId).picks.Count; return step < thread.steps.Length ? thread.steps[step] : null;
    }
    public int UnreadCount(string contactId) { var t = Definition.Chat(contactId); return t == null || Chat(contactId).opened ? 0 : t.history.Count(l => l.kind == MorningContent.ChatLineKind.Incoming && l.unread); }
    public void MarkChatOpened(string contactId) { var c = Chat(contactId); if (c.opened) return; c.opened = true; Changed?.Invoke(); }
    public bool ChooseChatReply(string contactId, int choice)
    {
        var thread = Definition.Chat(contactId); var step = PendingStep(contactId);
        if (thread == null || step == null || choice < 0 || choice >= step.choices.Length) return false;
        var c = Chat(contactId); var picked = step.choices[choice];
        choices.Add(new Choice { day = currentDay, source = "laptop", entry = contactId + "." + (c.picks.Count + 1), reply = string.IsNullOrEmpty(picked.storyValue) ? picked.text : picked.storyValue });
        c.picks.Add(choice); c.opened = true;
        SetStoryValue(thread.storyValueId, picked.storyValue);
        if (c.picks.Count >= thread.steps.Length) FinishChat(contactId, false);
        Changed?.Invoke(); return true;
    }
    public bool LeaveChatOnRead(string contactId)
    {
        var thread = Definition.Chat(contactId);
        if (thread == null || IsChatFinished(contactId)) return false;
        var c = Chat(contactId); c.opened = true;
        choices.Add(new Choice { day = currentDay, source = "laptop", entry = contactId + "." + (c.picks.Count + 1), reply = thread.leftOnReadValue });
        SetStoryValue(thread.storyValueId, thread.leftOnReadValue);
        FinishChat(contactId, true); Changed?.Invoke(); return true;
    }
    void FinishChat(string contactId, bool leftOnRead)
    {
        var c = Chat(contactId); c.finished = true; c.leftOnRead = leftOnRead;
        if (!Current.finishedChats.Contains(contactId)) Current.finishedChats.Add(contactId);
        if (AllChatsFinished) CompleteObjective(Definition.laptopObjectiveId);
    }
    // History plus everything already sent and received in this thread, oldest first.
    public List<MorningContent.ChatLine> Transcript(string contactId)
    {
        var thread = Definition.Chat(contactId); var lines = new List<MorningContent.ChatLine>(); if (thread == null) return lines;
        lines.AddRange(thread.history); var picks = Chat(contactId).picks;
        for (int i = 0; i < picks.Count && i < thread.steps.Length; i++)
        {
            var choice = thread.steps[i].choices[picks[i]];
            lines.Add(new MorningContent.ChatLine { kind = MorningContent.ChatLineKind.Outgoing, text = choice.Text });
            lines.AddRange(choice.replies);
        }
        return lines;
    }
    // Development/check helper: answers every remaining step with the first reply.
    public void DebugFinishAllChats() => FinishChatsWithFirstReply();
    // Skipping the laptop: every remaining message gets its first reply, so story values come out as if picked.
    public void FinishChatsWithFirstReply() { foreach (var t in Definition.chats) { MarkChatOpened(t.contactId); while (PendingStep(t.contactId) != null && ChooseChatReply(t.contactId, 0)) { } } }
    // Development/check helper: everything the day requires before The Truth talks (chats on Day 1, the drawing on Day 2).
    public void DebugFinishMorningTasks() { DebugFinishAllChats(); foreach (var o in Definition.objectives.TakeWhile(o => o.id != Definition.truthObjectiveId)) if (o.required) CompleteObjective(o.id); }
    public void DebugResetDay(int day) { if (Application.isEditor || Debug.isDebugBuild) ResetDay(day); }
    public void ResetDay(int day) => progress.RemoveAll(p => p.day == day);

    public bool ReplyToTruth(int reply)
    {
        if (Current.conversationStep >= Definition.conversation.Length) return false;
        var line = Definition.conversation[Current.conversationStep];
        if (reply < 0 || reply >= line.ReplyCount) return false;
        choices.Add(new Choice { day = currentDay, source = "truth", entry = Current.conversationStep.ToString(), reply = line.ReplyId(reply) });
        Current.conversationStep++;
        if (Current.conversationStep == Definition.conversation.Length) CompleteObjective(Definition.truthObjectiveId);
        Changed?.Invoke(); return true;
    }
    public void BeginNextDay()
    {
        if (currentDay >= Mathf.Min(3, content.days.Length)) return;
        currentDay++; var unused = Current; Changed?.Invoke();
    }
}
