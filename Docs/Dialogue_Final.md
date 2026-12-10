# The Corpse Beside My Bed — Final dialogue script (EN / VI)

Import guide for Claude Code. Keys follow the existing naming in the Localization tables.

**Laptop chats exist on Day 1 only.** Day 2 and Day 3 have no chats (the laptop shows `chat.none`); their mornings use the activities in Docs/Dialogue_Puzzles.md. All `chat.d2.*` and `chat.d3.*` keys and `day2.talk1.*` were removed.

- **Morning table**: laptop chats (`chat.*`) and The Truth morning talks (`dayN.talkM.*`).
- **Dialogue table**: the ending (`ending.*`).
- **GameUI table**: pause menu, game over, result screens, ending card (`pause.*`, `gameover.*`, `result.*`, `endcard.*`, `speaker.*`, `prompt.*`).
- Replace every `[DRAFT]` entry. Keep already-finished entries (Day 1 Mom, all night introductions, the opening) unchanged.
- Chat line kinds: **In** = incoming, **Out** = outgoing (the player's own past message), **Date** = date separator, **Sys** = system line.
- **If** = show this history line only when the story value matches (needs the small "conditional history line" feature, see prompt).
- Story values written by each choice are given as `→ value`.
- Pronouns in Vietnamese: Mom ↔ son: *mẹ / con*. Khoa ↔ protagonist: *tao / mày*. Vy ↔ protagonist: *tớ / cậu*. The Truth ↔ protagonist: *tôi / cậu*. Protagonist's thoughts: *mình*.
- Day 1 = Monday, Day 2 = Tuesday, Day 3 = Wednesday.

---

## DAY 1 — Monday

### Khoa (D1_KHOA) — add the replies that are missing

| Key | EN | VI |
|---|---|---|
| chat.d1.khoa.s0.c0 → `replied_still_here` | Still here. *(exists)* | Vẫn còn đây. *(exists)* |
| chat.d1.khoa.s0.c0.r0 | weird way to say it | trả lời gì kì vậy |
| chat.d1.khoa.s0.c0.r1 | but ok. glad you're still here | mà thôi. còn ở đây là tốt rồi |
| chat.d1.khoa.s0.c1 → `replied_busy` | Busy lately, sorry. *(exists)* | Dạo này bận, xin lỗi nhé. *(exists)* |
| chat.d1.khoa.s0.c1.r0 | all good | không sao |
| chat.d1.khoa.s0.c1.r1 | you used to call me every night to complain about chemistry lol | hồi đó đêm nào mày cũng gọi tao than môn hóa lol |
| chat.d1.khoa.s0.c1.r2 | anyway. take care man | thôi. giữ sức khỏe nha mày |

### Vy (D1_VY) — add the replies that are missing

| Key | EN | VI |
|---|---|---|
| chat.d1.vy.s0.c0 → `replied_tired` | yeah. just tired. *(exists)* | ừ. chỉ hơi mệt. *(exists)* |
| chat.d1.vy.s0.c0.r0 | ok. tired is allowed | ok. mệt thì được phép |
| chat.d1.vy.s0.c0.r1 | drink some water. that's an order | uống nước đi. lệnh đấy |
| chat.d1.vy.s0.c1 → `replied_lol` | lol *(exists)* | lol *(exists)* |
| chat.d1.vy.s0.c1.r0 | lol is not an answer | lol không phải câu trả lời |
| chat.d1.vy.s0.c1.r1 | but i'll take it | nhưng tớ nhận tạm |

### The Truth — Morning 1 (replace day1.talk1–3 with talk1–7)

Unlocks after the laptop objective is complete. Each talk = one Truth line + two player replies; both replies continue to the next talk.

| Key | EN | VI |
|---|---|---|
| day1.talk1.line | Hello there. | Chào cậu. |
| day1.talk1.reply1 | ...I haven't slept in days. I'm seeing things. | ...Mấy hôm nay mình không ngủ được. Chắc mình đang thấy ảo giác. |
| day1.talk1.reply2 | Who are you? | Cậu là ai? |
| day1.talk2.line | I read your mother's messages with you. You hate them, huh? | Tôi đọc tin nhắn của mẹ cậu cùng cậu rồi. Cậu ghét họ, phải không? |
| day1.talk2.reply1 | I don't. | Không. |
| day1.talk2.reply2 | Don't say that. | Đừng nói thế. |
| day1.talk3.line | Seems like it to me. "Ok." That's all she gets? | Tôi thấy thì có đấy. "Vâng." Mẹ cậu chỉ nhận được có thế thôi à? |
| day1.talk3.reply1 | I just... don't know how to talk to them. | Tôi chỉ... không biết nói chuyện với họ thế nào. |
| day1.talk3.reply2 | What else am I supposed to say? | Thế tôi phải nói gì nữa? |
| day1.talk4.line | Go on. Say the rest. You've been rehearsing it for months. | Nói tiếp đi. Cậu tập đoạn này mấy tháng nay rồi mà. |
| day1.talk4.reply1 | I feel like a burden. I'm not the son they wanted. | Tôi thấy mình là gánh nặng. Tôi không phải đứa con họ mong muốn. |
| day1.talk4.reply2 | ...I'm not a good son. | ...Tôi không phải đứa con ngoan. |
| day1.talk5.line | And? | Rồi sao nữa? |
| day1.talk5.reply1 | I don't deserve their love. | Tôi không xứng đáng với tình thương của họ. |
| day1.talk5.reply2 | I don't deserve any of it. | Tôi không xứng đáng với bất cứ thứ gì. |
| day1.talk6.line | There it is. You say it so easily. Like it's a fact, not a feeling. | Đấy. Cậu nói điều đó dễ dàng quá. Như thể nó là sự thật, chứ không phải cảm xúc. |
| day1.talk6.reply1 | Isn't it? | Chẳng phải sao? |
| day1.talk6.reply2 | ... | ... |
| day1.talk7.line | Go to bed. He's waiting for you. He always is. | Đi ngủ đi. Hắn đang đợi cậu. Lúc nào hắn cũng đợi. |
| day1.talk7.reply1 | I know. | Tôi biết. |
| day1.talk7.reply2 | Leave me alone. | Để tôi yên. |

---

## DAY 2 — Tuesday

### The Truth — Morning 2 (talk2–6; plays after the torn-drawing puzzle and d2.truth1–3, see Dialogue_Puzzles.md)

| Key | EN | VI |
|---|---|---|
| day2.talk2.line | Everything that came for you last night, you already knew. You've been holding your breath around people for months. | Tất cả những thứ tìm đến cậu đêm qua, cậu đều biết cả. Mấy tháng nay cậu đã nín thở mỗi khi ở gần người khác rồi. |
| day2.talk2.reply1 | That's not the same. | Đó đâu phải cùng một chuyện. |
| day2.talk2.reply2 | ...I know. | ...Tôi biết. |
| day2.talk3.line | Nobody wrote today. You noticed. | Hôm nay chẳng ai nhắn. Cậu để ý rồi đấy. |
| day2.talk3.reply1 | I wasn't waiting. | Tôi đâu có chờ. |
| day2.talk3.reply2 | Why would they keep trying? | Sao họ phải cố mãi chứ? |
| day2.talk4.line | Look at all these doors people keep holding open for you. And you, standing very still, hoping their arms get tired. | Nhìn xem, bao nhiêu cánh cửa người ta cứ giữ mở cho cậu. Còn cậu thì đứng im thật im, mong họ mỏi tay. |
| day2.talk4.reply1 | Maybe they should. | Có lẽ họ nên mỏi thật. |
| day2.talk4.reply2 | I'm scared of what they'll see. | Tôi sợ họ thấy tôi thế này. |
| day2.talk5.line | If someone knocks tonight, you'll hold your breath. Just like you practiced. | Nếu tối nay có ai gõ cửa, cậu sẽ nín thở. Đúng như cậu đã tập. |
| day2.talk5.reply1 | Stop. | Thôi đi. |
| day2.talk5.reply2 | ... | ... |
| day2.talk6.line | Things get louder once you start listening. Tonight will be worse. | Một khi đã bắt đầu lắng nghe, mọi thứ sẽ ồn ào hơn. Đêm nay sẽ tệ hơn. |
| day2.talk6.reply1 | I'll get through it. | Tôi sẽ vượt qua được. |
| day2.talk6.reply2 | I'm tired. | Tôi mệt rồi. |

---

## DAY 3 — Wednesday

### The Truth — Morning 3 (talk1–7; the face-glass activity follows, see Dialogue_Puzzles.md)

| Key | EN | VI |
|---|---|---|
| day3.talk1.line | Last night. | Đêm qua. |
| day3.talk1.reply1 | Don't. | Đừng. |
| day3.talk1.reply2 | ... | ... |
| day3.talk2.line | He's heavier now, isn't he? He takes up more of the bed every night. | Hắn nặng hơn rồi, phải không? Mỗi đêm hắn lại chiếm thêm một chút giường. |
| day3.talk2.reply1 | He's always been there. | Hắn lúc nào chẳng ở đó. |
| day3.talk2.reply2 | I don't want to talk about him. | Tôi không muốn nói về hắn. |
| day3.talk3.line | In that drawing, everyone was smiling. When did you last laugh? | Trong bức tranh đó, ai cũng cười. Lần cuối cậu cười là khi nào? |
| day3.talk3.reply1 | I don't remember. | Tôi không nhớ. |
| day3.talk3.reply2 | Don't bring that up. | Đừng nhắc chuyện đó. |
| day3.talk4.line | You keep telling yourself you're protecting them by disappearing. That they'd be lighter without you. That's his voice, not yours. | Cậu cứ tự nhủ rằng biến mất là đang bảo vệ họ. Rằng không có cậu, họ sẽ nhẹ nhõm hơn. Đó là giọng của hắn, không phải của cậu. |
| day3.talk4.reply1 | How do you know the difference? | Làm sao cậu phân biệt được? |
| day3.talk4.reply2 | Maybe he's right. | Biết đâu hắn nói đúng. |
| day3.talk5.line | Tonight he'll ask you to lie down with him. He'll be gentle about it. He always is. | Đêm nay hắn sẽ bảo cậu nằm xuống cạnh hắn. Hắn sẽ dịu dàng lắm. Lúc nào hắn cũng vậy. |
| day3.talk5.reply1 | And if I say no? | Nếu tôi từ chối thì sao? |
| day3.talk5.reply2 | I'm so tired. | Tôi mệt lắm rồi. |
| day3.talk6.line | Then look at him. Really look. That's all I can tell you. I'm only the truth. I can't choose for you. | Thì nhìn hắn đi. Nhìn cho thật kỹ. Tôi chỉ nói được đến thế. Tôi chỉ là sự thật, tôi không chọn thay cậu được. |
| day3.talk6.reply1 | Will you be there? | Cậu sẽ ở đó chứ? |
| day3.talk6.reply2 | ... | ... |
| day3.talk7.line | I'm always here. That's the problem, and the point. | Tôi lúc nào cũng ở đây. Đó là vấn đề, mà cũng là lý do. |
| day3.talk7.reply1 | ... | ... |
| day3.talk7.reply2 | Okay. | Ừ. |

---

## ENDING (fixed) — Dialogue table, sequence `Ending`

Plays after Night 3 is survived. Stage directions in *italics*.

*Black screen. The 6 AM chime. A long, shaky exhale. Fade in slowly to the bedroom in soft morning light. The corpse is gone. Small pieces of colored glass lie scattered on the sheet where it was; sunlight through them throws colored spots on the ceiling (same cookie as the opening). The camera is lying down, looking right at the empty half of the bed, like the opening.*

| Key | Speaker | EN | VI |
|---|---|---|---|
| ending.line00 | Thought | Quiet. | Yên tĩnh quá. |
| ending.line01 | Thought | ...It's gone. | ...Nó đi rồi. |
| ending.line02 | Thought | No. Not gone. Broken. | Không. Không phải đi. Mà vỡ rồi. |
| ending.line03 | Thought | Pieces of colored glass, all over the sheets. | Những mảnh thủy tinh màu vương khắp tấm ga. |
| ending.line04 | Thought | I'll probably keep finding them for a long time. | Chắc mình sẽ còn nhặt thấy chúng rất lâu nữa. |
| ending.line05 | Thought | The smell is gone, though. | Nhưng cái mùi thì hết rồi. |

*Player gets up (prompt "[E] Get up", as in the opening). The Truth sits on the desk, as every morning.*

| Key | Speaker | EN | VI |
|---|---|---|---|
| ending.line06 | TheTruth | Morning. | Chào buổi sáng. |
| ending.line07 | TheTruth | You're still here. | Cậu vẫn còn ở đây. |
| ending.line08 | Protagonist | Yeah. | Ừ. |
| ending.line09 | Protagonist | Still here. | Vẫn còn ở đây. |
| ending.line10 | TheTruth | He'll come back some nights. You know that. | Sẽ có những đêm hắn quay lại. Cậu biết mà. |
| ending.line11 | TheTruth | But now you know how to look at him. | Nhưng giờ cậu biết cách nhìn thẳng vào hắn rồi. |

*The phone on the floor starts vibrating. Its screen shows "MOM". Objective: "Answer the phone". Prompt: "[E] Answer the phone". On answer: fade to black; the rest is text only, with the phone line sound.*

| Key | Speaker | EN | VI |
|---|---|---|---|
| ending.line12 | Mom | Hello? ...Is that you? | Alô? ...Con đấy à? |
| ending.line13 | Mom | You picked up. | Con nghe máy rồi. |
| ending.line14 | Protagonist | Hi, Mom. | Con chào mẹ. |
| ending.line15 | Protagonist | ...Can I come home for a while? | ...Con về nhà ít hôm được không mẹ? |
| ending.line16 | Mom | Of course. Of course you can. | Được chứ. Được chứ con. |

*Hold on black for 2 seconds. Fade to white, then the end card.*

### End card (GameUI table)

| Key | EN | VI |
|---|---|---|
| endcard.title | The Corpse Beside My Bed | The Corpse Beside My Bed |
| endcard.line | Some nights, he comes back. That's okay. You don't have to face him alone. | Sẽ có những đêm hắn quay lại. Không sao cả. Bạn không phải đối mặt với hắn một mình. |
| endcard.support | If you're struggling, please talk to someone you trust. | Nếu bạn đang gặp khó khăn, hãy tìm đến một người bạn tin tưởng. |
| endcard.credit1 | A game by Phan Trung Nguyên | Trò chơi của Phan Trung Nguyên |
| endcard.credit2 | Supervisor: ThS. Nguyễn Minh Đức | Giảng viên hướng dẫn: ThS. Nguyễn Minh Đức |
| endcard.credit3 | Duy Tân University — 2026 | Đại học Duy Tân — 2026 |
| endcard.thanks | Thank you for playing. | Cảm ơn bạn đã chơi. |
| endcard.continue | Press any key | Nhấn phím bất kỳ |

---

## UI TEXT (GameUI table)

### Speakers and prompts

| Key | EN | VI |
|---|---|---|
| day1.obj.laptop / day2.obj.laptop / day3.obj.laptop | Reply to your messages | Trả lời tin nhắn |
| truth.finished | The Truth has nothing more to say. | The Truth không còn gì để nói nữa. |
| speaker.Mom | MOM | MẸ |
| speaker.Protagonist | ME | MÌNH |
| prompt.answerPhone | [E] Answer the phone | [E] Nghe điện thoại |
| objective.answerPhone | Answer the phone | Nghe điện thoại |
| phone.calling | MOM — CALLING | MẸ — ĐANG GỌI |
| laptop.title | CHAT.EXE | CHAT.EXE |
| laptop.titleSender | CHAT.EXE - {0} | CHAT.EXE - {0} |

### Pause menu

| Key | EN | VI |
|---|---|---|
| pause.title | PAUSED | TẠM DỪNG |
| pause.resume | Resume | Tiếp tục |
| pause.settings | Settings | Cài đặt |
| pause.mainMenu | Quit to main menu | Về màn hình chính |
| pause.quit | Quit game | Thoát trò chơi |
| pause.confirmNight | Tonight's progress will be lost. Are you sure? | Tiến trình đêm nay sẽ mất. Bạn chắc chứ? |
| pause.confirm | Unsaved progress will be lost. Are you sure? | Tiến trình chưa lưu sẽ mất. Bạn chắc chứ? |
| pause.yes | Yes | Có |
| pause.no | No | Không |
| pause.back | Back | Quay lại |

### Game over (shown after the jumpscare; no reason line)

| Key | EN | VI |
|---|---|---|
| gameover.title | YOU DIDN'T MAKE IT TO 6 AM | CẬU ĐÃ KHÔNG TRỤ ĐƯỢC ĐẾN 6 GIỜ SÁNG |
| result.retry | Try again | Thử lại |
| result.mainMenu | Main menu | Màn hình chính |

### Night survived

| Key | EN | VI |
|---|---|---|
| result.wonTitle | 6 AM | 6 GIỜ SÁNG |
| result.wonSub | NIGHT {0} SURVIVED | ĐÃ QUA ĐÊM {0} |
| result.nextMorning | Continue | Tiếp tục |
| result.wonNext | *(remove)* | *(remove)* |
| result.wonLast | *(remove — Night 3 goes straight to the ending)* | *(remove)* |

### Settings and controls

| Key | EN | VI |
|---|---|---|
| settings.hints | Hints | Gợi ý |
| settings.on | On | Bật |
| settings.off | Off | Tắt |
| pause.controls | Controls | Điều khiển |
| controls.move | W A S D — Move | W A S D — Di chuyển |
| controls.look | Mouse — Look | Chuột — Nhìn |
| controls.interact | E — Interact | E — Tương tác |
| controls.breath | R (hold) — Hold your breath | R (giữ) — Nín thở |
| controls.flashlight | F — Flashlight | F — Đèn pin |
| controls.blanket | Space (hold) — Hide under the blanket | Space (giữ) — Trùm chăn |
| controls.resist | Q (hold) — Resist | Q (giữ) — Chống cự |
| controls.pause | Esc — Pause | Esc — Tạm dừng |
