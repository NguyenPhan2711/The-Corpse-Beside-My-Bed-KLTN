using System;
using UnityEngine;
using UnityEngine.Localization;

// Player-facing text lives in the Morning string table (edit it per language in the localized fields).
// The hidden original strings stay as fallbacks, and replies keep them as language-independent choice records.
[CreateAssetMenu(menuName = "Bedroom/Morning content")]
public sealed class MorningContent : ScriptableObject
{
    [Serializable] public class Objective
    {
        public string id; [HideInInspector] public string label; public LocalizedString localizedLabel = new LocalizedString(); public bool required = true;
        public string Label => GameText.Resolve(localizedLabel, label);
    }
    [Serializable] public class Conversation
    {
        [HideInInspector, TextArea] public string line; public LocalizedString localizedLine = new LocalizedString();
        [HideInInspector] public string[] replies; public LocalizedString[] localizedReplies = Array.Empty<LocalizedString>();
        public string Line => GameText.Resolve(localizedLine, line);
        public int ReplyCount => Count(replies, localizedReplies);
        public string Reply(int index) => ReplyText(replies, localizedReplies, index);
        public string ReplyId(int index) => ReplyRecord(replies, localizedReplies, index);
    }
    static int Count(string[] ids, LocalizedString[] texts) => Mathf.Max(ids?.Length ?? 0, texts?.Length ?? 0);
    static string ReplyText(string[] ids, LocalizedString[] texts, int i) => GameText.Resolve(texts != null && i < texts.Length ? texts[i] : null, ids != null && i < ids.Length ? ids[i] : "");
    // Recorded choices must not depend on the language: use the original English reply, or the table key for replies added later.
    static string ReplyRecord(string[] ids, LocalizedString[] texts, int i) => ids != null && i < ids.Length ? ids[i] : texts[i].TableEntryReference.ToString();

    // ---------------- Laptop chat ----------------
    [Serializable] public class ChatContact
    {
        [Tooltip("Stable id used by threads, progress and story values (e.g. mom).")] public string id;
        [HideInInspector] public string name; public LocalizedString localizedName = new LocalizedString();
        [Tooltip("Letter shown in the square avatar.")] public string initial = "?";
        public Color color = Color.gray;
        public string Name => GameText.Resolve(localizedName, name);
    }
    public enum ChatLineKind { DateSeparator, Incoming, Outgoing, System }
    [Serializable] public class ChatLine
    {
        public ChatLineKind kind = ChatLineKind.Incoming;
        [HideInInspector, TextArea] public string text; public LocalizedString localizedText = new LocalizedString();
        [Tooltip("Clock time shown with the line (e.g. 06:12). Leave empty for none.")] public string time;
        [Tooltip("Incoming lines the player has not read yet (counted in the unread box until the chat is opened).")] public bool unread;
        [Tooltip("Optional condition: show this history line only when this story value id (e.g. D1_MOM)...")] public string storyValueId;
        [Tooltip("...currently has this value (e.g. replied_ok). Leave the id empty to always show the line.")] public string storyValue;
        [Tooltip("Replies only: seconds before this line arrives after the previous message (0 = the normal delay). The typing indicator shows for the last moments.")]
        [Min(0)] public float typingDelay;
        public bool HasCondition => !string.IsNullOrEmpty(storyValueId);
        public string Text => GameText.Resolve(localizedText, text);
    }
    [Serializable] public class ChatChoice
    {
        [HideInInspector] public string text; public LocalizedString localizedText = new LocalizedString();
        [Tooltip("Written to the thread's story value when picked (e.g. replied_fine).")] public string storyValue;
        [Tooltip("Lines the contact sends back after this reply.")] public ChatLine[] replies = Array.Empty<ChatLine>();
        public string Text => GameText.Resolve(localizedText, text);
    }
    [Serializable] public class ChatStep { [Tooltip("One or two replies. 'Leave it on read' is always offered as well.")] public ChatChoice[] choices = Array.Empty<ChatChoice>(); }
    public enum LeftOnReadReaction { Nothing, TypingThenStops }
    [Serializable] public class ChatThread
    {
        public string contactId;
        [Tooltip("Status under the name in the chat header (e.g. ONLINE, AWAY 3 MIN).")] [HideInInspector] public string status; public LocalizedString localizedStatus = new LocalizedString();
        public ChatLine[] history = Array.Empty<ChatLine>();
        public ChatStep[] steps = Array.Empty<ChatStep>();
        [Tooltip("Story value id written by every choice in this thread (e.g. D1_MOM).")] public string storyValueId;
        public string leftOnReadValue = "left_on_read";
        public LeftOnReadReaction onLeftOnRead = LeftOnReadReaction.Nothing;
        public string Status => GameText.Resolve(localizedStatus, status);
        public int UnreadCount { get { int n = 0; foreach (var l in history) if (l.kind == ChatLineKind.Incoming && l.unread) n++; return n; } }
    }
    [Serializable] public class Day
    {
        public string title;
        public Objective[] objectives;
        [Tooltip("Chats on the laptop, in list order.")] public ChatThread[] chats = Array.Empty<ChatThread>();
        [Tooltip("Clock shown on the laptop taskbar.")] public string laptopClock = "06:47";
        [Range(0, 100)] public int laptopBattery = 23;
        [Tooltip("Shows the battery in red.")] public bool laptopBatteryLow;
        public Conversation[] conversation;
        public string laptopObjectiveId = "laptop";
        public string truthObjectiveId = "truth";
        public int ChatStepCount { get { int n = 0; foreach (var c in chats) n += c.steps.Length; return n; } }
        public ChatThread Chat(string contactId) => Array.Find(chats, c => c.contactId == contactId);
    }
    [Tooltip("Contacts in list order.")] public ChatContact[] contacts = Array.Empty<ChatContact>();
    public Day[] days;
    public ChatContact Contact(string id) => Array.Find(contacts, c => c.id == id);
}
