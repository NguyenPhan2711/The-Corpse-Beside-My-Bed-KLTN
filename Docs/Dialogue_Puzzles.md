# Day 2 and Day 3 — new morning activities (EN / VI)

Import guide for Claude Code. Same conventions as Docs/Dialogue_Final.md (The Truth ↔ protagonist: *tôi / cậu*; thoughts: *mình*).
New keys go in the **Morning** table, objectives/prompts in **GameUI**. Objectives and prompts follow the Hints setting (hidden when Hints is off). Thoughts and The Truth's lines always show.

Day 1 is unchanged (laptop chats + The Truth). **Day 2 and Day 3 have no laptop chats**: opening the laptop shows only `chat.none`, and it is not an objective. The required objective is the new activity.

---

## DAY 2 — The torn drawing

### Order
1. Wake up as usual (opening thoughts, "[E] Get up").
2. A torn scrap of paper lies on the floor next to the bed. Looking at it shows `d2.find.first` + `d2.find.more`; picking it up starts the objective.
3. Find the other 5 pieces (one line per spot, shown when picked up).
4. At the desk: "[E] Put the pieces together" → assembly view (6 pieces, drag to place, right-click to rotate).
5. When complete: the finished drawing stays on screen while `d2.done.*` play, then The Truth reacts (`d2.truth.*`).
6. Then the normal Day 2 talks with The Truth, **starting at day2.talk2** (talk1 is replaced by the reaction).
7. Go to bed → Night 2.

### Thoughts while searching (Morning table, speaker Thought)

| Key | Where | EN | VI |
|---|---|---|---|
| d2.find.first | first piece, floor by the bed | A scrap of paper. Crayon. | Một mẩu giấy. Vẽ bằng bút sáp. |
| d2.find.more | after the first piece | There's more of it somewhere. | Chắc còn mấy mảnh nữa đâu đây. |
| d2.find.bed | under the bed | Under the bed. I don't like reaching under there. | Dưới gầm giường. Mình không thích thò tay vào đó chút nào. |
| d2.find.bin | in the bin | I threw this away. When? | Mình đã vứt nó đi. Từ bao giờ nhỉ? |
| d2.find.drawer | desk drawer | But I kept this one. | Nhưng mảnh này thì mình lại giữ. |
| d2.find.laptop | behind the laptop | Behind the laptop. Out of sight. | Sau cái laptop. Khuất mắt. |
| d2.find.window | windowsill | By the window. | Cạnh cửa sổ. |
| d2.find.all | when all 6 are found | That's all of it. | Đủ cả rồi. |

### Drawing complete (speaker Thought)

| Key | EN | VI |
|---|---|---|
| d2.done.line0 | It's a drawing. Mine. I must have been seven. | Là một bức tranh. Của mình. Chắc hồi đó mình mới bảy tuổi. |
| d2.done.line1 | Mom. Me. Khoa, missing a front tooth. | Mẹ. Mình. Thằng Khoa, sún một cái răng cửa. |
| d2.done.line2 | And a little box with legs. I wrote "my friend" under it. | Và một cái hộp nhỏ có chân. Mình còn viết chữ "bạn tớ" bên dưới. |
| d2.done.line3 | Everyone's smiling. Even the sun. | Ai cũng cười. Cả ông mặt trời cũng cười. |

### The Truth reacts (talk format: one line + two replies; both continue)

| Key | EN | VI |
|---|---|---|
| d2.truth1.line | You remember me now. | Giờ thì cậu nhớ ra tôi rồi. |
| d2.truth1.reply1 | You're... from this? | Cậu... là từ bức tranh này à? |
| d2.truth1.reply2 | I tore it up. | Tôi đã xé nó đi. |
| d2.truth2.line | You drew me the year you stopped being afraid of the dark. You told me everything back then. | Cậu vẽ tôi vào cái năm cậu hết sợ bóng tối. Hồi đó, chuyện gì cậu cũng kể với tôi. |
| d2.truth2.reply1 | I was a kid. | Hồi đó tôi còn bé. |
| d2.truth2.reply2 | ... | ... |
| d2.truth3.line | Then you tore it up, the year you stopped telling anyone anything. | Rồi cậu xé nó đi, vào cái năm cậu thôi không kể với ai điều gì nữa. |
| d2.truth3.reply1 | I'm sorry. | Xin lỗi. |
| d2.truth3.reply2 | It's just a drawing. | Chỉ là một bức tranh thôi. |

### Objectives and prompts (GameUI)

| Key | EN | VI |
|---|---|---|
| objective.findPieces | Find the torn pieces ({0}/6) | Tìm các mảnh giấy bị xé ({0}/6) |
| objective.assemble | Put the drawing back together | Ghép lại bức tranh |
| prompt.pickUpPiece | [E] Pick up | [E] Nhặt lên |
| prompt.assemble | [E] Put the pieces together | [E] Ghép các mảnh lại |
| puzzle.help | Drag a piece into place · Right-click to rotate | Kéo mảnh giấy vào đúng chỗ · Chuột phải để xoay |
| chat.none | No new messages | Không có tin nhắn mới |

---

## DAY 3 — Taking the glass off his face

### Order
1. Wake up as usual. Only the face glass is left on the corpse.
2. The normal Day 3 talks with The Truth (day3.talk1–7). talk6 ("Then look at him. Really look.") leads into the activity.
3. `d3.pry.intro0`, `d3.pry.intro1` → objective: find something to pry with → the metal ruler on the desk.
4. Sit on the edge of the bed → close-up over the corpse's face → remove the 12 glass pieces.
5. When the last piece is off: `d3.reveal.*`, then The Truth (from the desk) says `d3.truth.after`.
6. Go to bed → Night 3. The face is already bare, so Night 3 no longer plays the glass-breaking intro.

### Thoughts (speaker Thought unless noted)

| Key | When | EN | VI |
|---|---|---|---|
| d3.pry.intro0 | after the Truth talks | His face is the only part still covered. | Chỉ còn khuôn mặt hắn là vẫn bị che. |
| d3.pry.intro1 | | I need something to pry it with. | Mình cần thứ gì đó để cạy. |
| d3.pry.ruler | taking the ruler | This will do. | Cái này được đấy. |
| d3.pry.first | after piece 1 | It's cold. Colder than glass should be. | Lạnh quá. Lạnh hơn thủy tinh thường. |
| d3.pry.quiet | after piece 4 | Every piece I take off, the room gets a little quieter. | Mỗi mảnh gỡ ra, căn phòng lại yên ắng hơn một chút. |
| d3.pry.jaw | after piece 8 | I know this jaw. I know this chin. | Mình biết cái cằm này. Mình biết rõ nó. |
| d3.pry.calm | when Unease is full | Slow down. Breathe. | Chậm lại. Thở đi. |
| d3.reveal.line0 | last piece off | ...It's me. | ...Là mình. |
| d3.reveal.line1 | | It's always been me. | Lúc nào cũng là mình. |
| d3.reveal.line2 | | I look so tired. | Trông mình mệt mỏi quá. |
| d3.truth.after | speaker TheTruth | Now you've seen him. Go to bed. I'll be here. | Giờ thì cậu thấy hắn rồi. Đi ngủ đi. Tôi ở đây. |

### Objectives and prompts (GameUI)

| Key | EN | VI |
|---|---|---|
| objective.findTool | Find something to pry with | Tìm thứ gì đó để cạy |
| prompt.takeRuler | [E] Take the ruler | [E] Lấy cây thước |
| objective.removeGlass | Take the glass off his face ({0}/12) | Gỡ kính khỏi mặt hắn ({0}/12) |
| prompt.sitBed | [E] Sit on the bed | [E] Ngồi xuống giường |
| prompt.pry | Hold [LMB] on a piece · move the mouse to loosen it | Giữ [Chuột trái] vào một mảnh · di chuột để nới lỏng |
| prompt.calm | Hold [R] to breathe | Giữ [R] để hít thở |
