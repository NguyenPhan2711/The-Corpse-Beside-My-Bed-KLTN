using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Assembly view in the pixel style (PixelUi): a dark desk top, the faint outline of the sheet, and the six torn pieces
// around it. Left button drags, right click turns a piece 90 degrees. A piece locks when it is upright and close to its
// place (rects from ChildDrawing_Pieces.json). Sits under the HUD canvas, so thoughts appear on top of the drawing.
public sealed class TornDrawingView : MonoBehaviour
{
    [Serializable] public sealed class PieceRect { public int piece, x, y, w, h; }
    [Serializable] public sealed class Layout { public int width, height; public PieceRect[] pieces; }

    public Sprite fullDrawing; public Sprite[] pieceSprites = new Sprite[6];
    [Tooltip("ChildDrawing_Pieces.json: each piece's rect in the full image, origin top-left.")] public TextAsset layoutFile;
    [Tooltip("Tiny5 pixel font (PixelFontBuilder).")] public TMP_FontAsset font;
    [Tooltip("Starting places around the sheet: x -1..1 is the left..right screen edge, y -1..1 bottom..top.")]
    public Vector2[] startPlaces = { new Vector2(.80f, -.61f), new Vector2(-.80f, .62f), new Vector2(-.79f, -.62f), new Vector2(.79f, .63f), new Vector2(-.78f, -.01f), new Vector2(.81f, .01f) };
    [Tooltip("Height of the sheet as a share of the screen. Leaves room for three pieces on each side and for the thoughts below.")] [Range(.3f, .9f)] public float sheetHeight = .625f;
    [Tooltip("Starting turns, in quarter turns clockwise.")] public int[] startTurns = { 1, 0, 2, 3, 1, 0 };
    [Tooltip("How close (share of the sheet's height) an upright piece must be to lock.")] [Range(.01f, .2f)] public float snapDistance = .07f;
    [Tooltip("Sting when the last piece locks and the drawing is whole. Optional.")] public AudioClip completeClip; [Range(0, 1)] public float completeVolume = .8f;
    [Tooltip("Picked up / put down (not in place) / locks into its place. Optional.")] public AudioClip pickUpClip, placeClip, snapClip; [Range(0, 1)] public float paperVolume = .7f;
    public void PlayPickUp() => Sound(pickUpClip, paperVolume);
    void Sound(AudioClip clip, float volume) { if (!clip) return; if (!source) source = GameAudio.NewSource(gameObject); source.PlayOneShot(clip, volume); }

    public event Action Completed;
    public bool IsOpen => root && root.gameObject.activeSelf;
    public int PlacedCount => locked.Count(l => l);
    public bool IsLocked(int piece) => locked[piece];
    public int Turn(int piece) => turns[piece];

    static readonly Color Desk = PixelUi.Hex(0x17120F), DeskLine = PixelUi.Hex(0x100C0A), SheetFill = PixelUi.Hex(0x221B16), SheetEdge = PixelUi.Hex(0x4A3F35);
    const int UnderHud = 90; // the HUD canvas, with the dialogue box, is 100
    Layout layout; Canvas canvas; RectTransform root, sheet, pieceRoot; RectTransform[] pieces; Image finished; TMP_Text help; AudioSource source;
    readonly Vector2[] places = new Vector2[6]; // centre, in sheet heights from the sheet's centre, so a resolution change keeps the arrangement
    readonly int[] turns = new int[6]; readonly bool[] locked = new bool[6]; bool started; int held = -1; Vector2 grip; float unit; Vector2 builtFor;

    void Awake() { layout = JsonUtility.FromJson<Layout>(layoutFile.text); }

    public void Open()
    {
        if (IsOpen) return;
        Build(); root.gameObject.SetActive(true); held = -1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }
    public void Close() { held = -1; if (root) root.gameObject.SetActive(false); }
    public void ResetPieces() { started = false; for (int i = 0; i < 6; i++) { locked[i] = false; turns[i] = 0; } if (root) { Destroy(root.gameObject); root = null; } }

    // ---------------- building ----------------
    void Build()
    {
        if (!canvas) canvas = PixelUi.CreateCanvas(transform, "Torn drawing canvas", UnderHud);
        if (root) { root.gameObject.SetActive(false); Destroy(root.gameObject); }
        float scale = PixelUi.Scale; var size = new Vector2(Screen.width, Screen.height) / scale; builtFor = new Vector2(Screen.width, Screen.height);
        unit = Mathf.Min(size.y * sheetHeight / layout.height, size.x * .47f / layout.width); // narrow screens: keep the side room
        root = PixelUi.Stretch(canvas.transform, "Torn drawing", Desk); root.GetComponent<Image>().raycastTarget = true; root.gameObject.SetActive(false);
        for (int i = 1; i < 6; i++) { var line = PixelUi.Stretch(root, "Desk board " + i, DeskLine); line.anchorMin = new Vector2(0, i / 6f); line.anchorMax = new Vector2(1, i / 6f); line.sizeDelta = new Vector2(0, 2); line.anchoredPosition = Vector2.zero; }
        sheet = PixelUi.Place(root, "Sheet", new Vector2(.5f, .5f), new Vector2(0, Mathf.Round(size.y * .06f)), new Vector2(layout.width, layout.height) * unit, SheetFill);
        Edge("Top", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1)); Edge("Bottom", Vector2.zero, new Vector2(1, 0), new Vector2(0, 1)); Edge("Left", Vector2.zero, new Vector2(0, 1), new Vector2(1, 0)); Edge("Right", new Vector2(1, 0), Vector2.one, new Vector2(1, 0));
        finished = PixelUi.Fill(PixelUi.Stretch(sheet, "Finished drawing"), Color.white); finished.sprite = fullDrawing; finished.enabled = false;
        pieceRoot = PixelUi.Place(sheet, "Pieces", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        if (!started)
        {
            started = true;
            for (int i = 0; i < 6; i++) { turns[i] = startTurns[i] & 3; places[i] = (new Vector2(startPlaces[i].x * size.x, startPlaces[i].y * size.y) / 2 - sheet.anchoredPosition) / sheet.sizeDelta.y; }
        }
        pieces = new RectTransform[6];
        foreach (int i in Enumerable.Range(0, 6).OrderBy(i => locked[i] ? 0 : 1))
        {
            var rect = layout.pieces.First(p => p.piece == i);
            pieces[i] = PixelUi.Place(pieceRoot, "Piece " + i, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, Color.white);
            pieces[i].sizeDelta = new Vector2(rect.w, rect.h) * unit; pieces[i].GetComponent<Image>().sprite = pieceSprites[i]; Apply(i);
        }
        help = PixelUi.Text(PixelUi.Place(root, "Help", new Vector2(.5f, 0), new Vector2(0, 4), new Vector2(size.x - 16, PixelUi.BodyLineHeight)), font, PixelUi.Body, PixelUi.Dim, TextAlignmentOptions.Center);
    }
    void Edge(string name, Vector2 min, Vector2 max, Vector2 thickness)
    {
        var rt = PixelUi.Stretch(sheet, "Edge " + name, SheetEdge); rt.anchorMin = min; rt.anchorMax = max; rt.sizeDelta = thickness; rt.anchoredPosition = Vector2.zero;
    }
    void Apply(int i)
    {
        if (locked[i]) { places[i] = Target(i); turns[i] = 0; }
        pieces[i].anchoredPosition = Snap(places[i] * sheet.sizeDelta.y); pieces[i].localRotation = Quaternion.Euler(0, 0, -90 * turns[i]);
    }
    Vector2 Snap(Vector2 v) { float s = PixelUi.Scale; return new Vector2(Mathf.Round(v.x * s) / s, Mathf.Round(v.y * s) / s); }
    // Where a piece belongs: its centre relative to the sheet's centre, in sheet heights.
    public Vector2 Target(int i) { var r = layout.pieces.First(p => p.piece == i); return new Vector2(r.x + r.w / 2f - layout.width / 2f, layout.height / 2f - r.y - r.h / 2f) / layout.height; }
    public Vector2 ScreenPoint(Vector2 place) => new Vector2(Screen.width, Screen.height) / 2 + (sheet.anchoredPosition + place * sheet.sizeDelta.y) * PixelUi.Scale;
    public Vector2 PieceScreenPoint(int i) => ScreenPoint(places[i]);
    Vector2 PlaceAt(Vector2 screen) => ((screen - new Vector2(Screen.width, Screen.height) / 2) / PixelUi.Scale - sheet.anchoredPosition) / sheet.sizeDelta.y;

    // ---------------- dragging ----------------
    void Update()
    {
        if (!IsOpen || GamePause.IsPaused) return;
        if (builtFor != new Vector2(Screen.width, Screen.height)) { held = -1; Build(); root.gameObject.SetActive(true); }
        bool playing = PlacedCount < 6;
        help.gameObject.SetActive(playing && GameSettings.HintsOn); if (help.gameObject.activeSelf) help.text = GameText.UI("puzzle.help");
        var mouse = Mouse.current; if (!playing || mouse == null) return;
        var pointer = PlaceAt(mouse.position.ReadValue());
        if (mouse.leftButton.wasPressedThisFrame) { held = PieceAt(pointer); if (held >= 0) { grip = places[held] - pointer; pieces[held].SetAsLastSibling(); Sound(pickUpClip, paperVolume); } }
        if (mouse.rightButton.wasPressedThisFrame)
        {
            int target = held >= 0 ? held : PieceAt(pointer);
            if (target >= 0)
            {
                turns[target] = (turns[target] + 1) & 3; if (held >= 0) grip = new Vector2(grip.y, -grip.x); // the held spot stays under the pointer
                pieces[target].SetAsLastSibling(); Apply(target); if (held < 0) TryLock(target);
            }
        }
        if (held < 0) return;
        var half = new Vector2(Screen.width, Screen.height) / (2 * PixelUi.Scale * sheet.sizeDelta.y); var centre = -sheet.anchoredPosition / sheet.sizeDelta.y;
        var to = pointer + grip; places[held] = new Vector2(Mathf.Clamp(to.x, centre.x - half.x, centre.x + half.x), Mathf.Clamp(to.y, centre.y - half.y, centre.y + half.y)); Apply(held);
        if (!mouse.leftButton.isPressed) { int dropped = held; held = -1; TryLock(dropped); if (!locked[dropped]) Sound(placeClip, paperVolume); }
    }
    // Topmost loose piece under the pointer.
    int PieceAt(Vector2 pointer)
    {
        int best = -1, order = -1;
        for (int i = 0; i < 6; i++)
        {
            if (locked[i]) continue;
            var half = pieces[i].sizeDelta / sheet.sizeDelta.y / 2 * .94f; if ((turns[i] & 1) == 1) half = new Vector2(half.y, half.x); var d = pointer - places[i];
            if (Mathf.Abs(d.x) <= half.x && Mathf.Abs(d.y) <= half.y && pieces[i].GetSiblingIndex() > order) { best = i; order = pieces[i].GetSiblingIndex(); }
        }
        return best;
    }
    void TryLock(int i)
    {
        if (turns[i] != 0 || Vector2.Distance(places[i], Target(i)) > snapDistance) return;
        locked[i] = true; Apply(i); pieces[i].SetAsFirstSibling(); Sound(snapClip, paperVolume);
        if (PlacedCount < 6) return;
        finished.enabled = true; // fills the hairline gaps between the torn edges
        Sound(completeClip, completeVolume);
        Completed?.Invoke();
    }
}
