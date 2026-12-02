# The Corpse Beside My Bed — Final dialogue script (EN / VI)

Import guide for Claude Code. Keys follow the existing naming in the Localization tables.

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

### Mom (D2_MOM) — left on read: typing then stops

History:

| Key | Kind | Time | If | EN | VI |
|---|---|---|---|---|---|
| chat.date.yesterday | Date | | | YESTERDAY *(exists)* | HÔM QUA *(exists)* |
| chat.d1.mom.h5 | In | 07:02 | | How are you doing? *(reuse)* | Dạo này con thế nào? *(reuse)* |
| chat.d2.mom.hy0 | Out | 07:40 | D1_MOM = replied_ok | Ok. | Vâng. |
| chat.date.today | Date | | | TODAY *(exists)* | HÔM NAY *(exists)* |
| chat.d2.mom.h1 | In | 06:15 | | Your father asked about you at dinner. | Tối qua bố hỏi về con lúc ăn cơm. |
| chat.d2.mom.h2 | In | 06:15 | | He wants to know if you're coming home for Tết. | Bố hỏi Tết này con có về không. |
| chat.d2.mom.h3 | In | 06:16 | | I told him you're busy with school. | Mẹ bảo con bận học. |

Step 0:

| Key | EN | VI |
|---|---|---|
| chat.d2.mom.s0.c0 → `will_try` | I'll try to come home. | Con sẽ cố về ạ. |
| chat.d2.mom.s0.c0.r0 | Really? | Thật hả con? |
| chat.d2.mom.s0.c0.r1 | I'll make thịt kho trứng. Your favorite. | Mẹ sẽ kho thịt trứng. Món con thích nhất. |
| chat.d2.mom.s0.c0.r2 | Don't tell your father yet. I want to see his face. | Đừng nói với bố vội. Mẹ muốn xem mặt bố lúc đó. |
| chat.d2.mom.s0.c1 → `cant_come` | I don't think I can this year. | Năm nay chắc con không về được ạ. |
| chat.d2.mom.s0.c1.r0 | Oh. | Thế à. |
| chat.d2.mom.s0.c1.r1 | Okay. School comes first. | Ừ. Việc học là trên hết. |
| chat.d2.mom.s0.c1.r2 | We'll still save you some bánh chưng. | Bố mẹ vẫn để phần bánh chưng cho con. |

### Khoa (D2_KHOA) — left on read: nothing

History:

| Key | Kind | Time | If | EN | VI |
|---|---|---|---|---|---|
| chat.date.yesterday | Date | | | YESTERDAY | HÔM QUA |
| chat.d1.khoa.h2 | In | 21:10 | | you still look exactly the same. are you okay? *(reuse)* | mày vẫn y hệt hồi đó. mày ổn không? *(reuse)* |
| chat.d2.khoa.hy0 | Out | 21:30 | D1_KHOA = replied_still_here | Still here. | Vẫn còn đây. |
| chat.d2.khoa.hy1 | Out | 21:30 | D1_KHOA = replied_busy | Busy lately, sorry. | Dạo này bận, xin lỗi nhé. |
| chat.date.today | Date | | | TODAY | HÔM NAY |
| chat.d2.khoa.h1 | In | 08:05 | | class reunion is in january | tháng 1 lớp mình họp lớp đấy |
| chat.d2.khoa.h2 | In | 08:05 | | everyone keeps asking about you | đứa nào cũng hỏi thăm mày |
| chat.d2.khoa.h3 | In | 08:06 | | i told them you're alive. that's all i know lol | tao bảo mày vẫn còn sống. tao chỉ biết có thế lol |

Step 0:

| Key | EN | VI |
|---|---|---|
| chat.d2.khoa.s0.c0 → `will_think` | I'll think about it. | Để tao suy nghĩ. |
| chat.d2.khoa.s0.c0.r0 | that's more than you said last year | thế còn hơn năm ngoái mày nói rồi |
| chat.d2.khoa.s0.c0.r1 | i'll save you a seat | tao giữ cho mày một chỗ |
| chat.d2.khoa.s0.c1 → `probably_not` | Probably not. | Chắc không đi đâu. |
| chat.d2.khoa.s0.c1.r0 | yeah. figured | ừ. tao đoán thế |
| chat.d2.khoa.s0.c1.r1 | it's not the same without you though | nhưng thiếu mày chán lắm |

### Vy (D2_VY) — left on read: nothing

History:

| Key | Kind | Time | If | EN | VI |
|---|---|---|---|---|---|
| chat.date.monday | Date | | | MONDAY *(exists)* | THỨ HAI *(exists)* |
| chat.d3.vy.h1 | In | 22:41 | | are u alive *(reuse)* | còn sống không đấy *(reuse)* |
| chat.d2.vy.hy0 | Out | 22:58 | D1_VY = replied_tired | yeah. just tired. | ừ. chỉ hơi mệt. |
| chat.d2.vy.hy1 | Out | 22:58 | D1_VY = replied_lol | lol | lol |
| chat.date.today | Date | | | TODAY | HÔM NAY |
| chat.d3.vy.h4 | In | 11:20 | | i can stop by after class if u want company *(reuse, same text as Day 3 history)* | tan học tớ ghé qua nếu cậu muốn có người bầu bạn *(reuse)* |
| chat.d2.vy.h2 | In | 11:20 | | i'll bring snacks. or not. no pressure | tớ mang đồ ăn vặt. hoặc không. không ép đâu |

Step 0:

| Key | EN | VI |
|---|---|---|
| chat.d2.vy.s0.c0 → `another_day` | maybe another day. | để hôm khác nhé. |
| chat.d2.vy.s0.c0.r0 | i'll pass by around 6 anyway | 6 giờ tớ vẫn ghé qua |
| chat.d2.vy.s0.c0.r1 | you don't have to open the door. i just want to know you're there | cậu không cần mở cửa đâu. tớ chỉ muốn biết cậu còn ở đó |
| chat.d2.vy.s0.c1 → `im_okay` | I'm okay. really. | tớ ổn mà. thật đấy. |
| chat.d2.vy.s0.c1.r0 | u said that yesterday too | hôm qua cậu cũng nói thế |
| chat.d2.vy.s0.c1.r1 | i'll pass by around 6. you don't have to open the door | 6 giờ tớ ghé. cậu không cần mở cửa đâu |

### The Truth — Morning 2 (replace day2.talk1–3 with talk1–6)

| Key | EN | VI |
|---|---|---|
| day2.talk1.line | You survived. Don't look so disappointed. | Cậu sống sót rồi. Đừng làm mặt thất vọng thế. |
| day2.talk1.reply1 | I'm not. | Tôi đâu có. |
| day2.talk1.reply2 | What was that last night? | Đêm qua là cái gì vậy? |
| day2.talk2.line | Everything that came for you last night, you already knew. You've been holding your breath around people for months. | Tất cả những thứ tìm đến cậu đêm qua, cậu đều biết cả. Mấy tháng nay cậu đã nín thở mỗi khi ở gần người khác rồi. |
| day2.talk2.reply1 | That's not the same. | Đó đâu phải cùng một chuyện. |
| day2.talk2.reply2 | ...I know. | ...Tôi biết. |
| day2.talk3.line | Your mother asked about Tết. Khoa asked about the reunion. Vy is coming at six. | Mẹ cậu hỏi chuyện Tết. Khoa hỏi chuyện họp lớp. Còn Vy, sáu giờ sẽ ghé qua. |
| day2.talk3.reply1 | I didn't ask them to. | Tôi đâu có nhờ họ. |
| day2.talk3.reply2 | Why do they keep trying? | Sao họ cứ cố mãi thế? |
| day2.talk4.line | Look at all these doors people keep holding open for you. And you, standing very still, hoping their arms get tired. | Nhìn xem, bao nhiêu cánh cửa người ta cứ giữ mở cho cậu. Còn cậu thì đứng im thật im, mong họ mỏi tay. |
| day2.talk4.reply1 | Maybe they should. | Có lẽ họ nên mỏi thật. |
| day2.talk4.reply2 | I'm scared of what they'll see. | Tôi sợ họ thấy tôi thế này. |
| day2.talk5.line | If she knocks tonight, you'll hold your breath. Just like you practiced. | Nếu tối nay cô ấy gõ cửa, cậu sẽ nín thở. Đúng như cậu đã tập. |
| day2.talk5.reply1 | Stop. | Thôi đi. |
| day2.talk5.reply2 | ... | ... |
| day2.talk6.line | Things get louder once you start listening. Tonight will be worse. | Một khi đã bắt đầu lắng nghe, mọi thứ sẽ ồn ào hơn. Đêm nay sẽ tệ hơn. |
| day2.talk6.reply1 | I'll get through it. | Tôi sẽ vượt qua được. |
| day2.talk6.reply2 | I'm tired. | Tôi mệt rồi. |

---

## DAY 3 — Wednesday

### Mom (D3_MOM) — left on read: typing then stops

History:

| Key | Kind | Time | If | EN | VI |
|---|---|---|---|---|---|
| chat.date.yesterday | Date | | | YESTERDAY | HÔM QUA |
| chat.d2.mom.h2 | In | 06:15 | | He wants to know if you're coming home for Tết. *(reuse)* | Bố hỏi Tết này con có về không. *(reuse)* |
| chat.d3.mom.hy0 | Out | 06:50 | D2_MOM = will_try | I'll try to come home. | Con sẽ cố về ạ. |
| chat.d3.mom.hy1 | In | 20:12 | D2_MOM = will_try | Your father smiled all evening after I told him. | Mẹ kể xong, bố cười suốt cả buổi tối. |
| chat.d3.mom.hy2 | Out | 06:50 | D2_MOM = cant_come | I don't think I can this year. | Năm nay chắc con không về được ạ. |
| chat.system.missedCall | Sys | 21:30 | | MISSED CALL *(exists)* | CUỘC GỌI NHỠ *(exists)* |
| chat.date.today | Date | | | TODAY | HÔM NAY |
| chat.d3.mom.h1 | In | 05:48 | | I dreamt about you last night. | Đêm qua mẹ mơ thấy con. |
| chat.d3.mom.h2 | In | 05:48 | | You were small. You were laughing at something on TV. | Con còn bé tí. Con đang cười vì cái gì đó trên ti vi. |
| chat.d3.mom.h3 | In | 05:49 | | I woke up and couldn't remember the last time I heard you laugh. | Mẹ tỉnh dậy mà không nhớ lần cuối nghe con cười là khi nào. |
| chat.d3.mom.h4 | In | 05:50 | | Call me when you wake up. Please. | Con dậy thì gọi cho mẹ nhé. Mẹ xin con. |

Step 0:

| Key | EN | VI |
|---|---|---|
| chat.d3.mom.s0.c0 → `will_call` | I'll call you tonight, Mom. | Tối nay con gọi mẹ ạ. |
| chat.d3.mom.s0.c0.r0 | Okay. | Ừ. |
| chat.d3.mom.s0.c0.r1 | I'll wait. | Mẹ đợi. |
| chat.d3.mom.s0.c0.r2 | I love you, sweetheart. | Mẹ thương con. |
| chat.d3.mom.s0.c1 → `sorry` | I'm sorry, Mom. | Con xin lỗi mẹ. |
| chat.d3.mom.s0.c1.r0 | Sorry for what? | Xin lỗi chuyện gì? |
| chat.d3.mom.s0.c1.r1 | You don't have to be sorry. | Con không cần xin lỗi. |
| chat.d3.mom.s0.c1.r2 | Just come home sometime. | Lúc nào rảnh thì về nhà nhé con. |

### Khoa (D3_KHOA) — left on read: nothing

History:

| Key | Kind | Time | If | EN | VI |
|---|---|---|---|---|---|
| chat.date.yesterday | Date | | | YESTERDAY | HÔM QUA |
| chat.d2.khoa.h1 | In | 08:05 | | class reunion is in january *(reuse)* | tháng 1 lớp mình họp lớp đấy *(reuse)* |
| chat.d3.khoa.hy0 | Out | 08:30 | D2_KHOA = will_think | I'll think about it. | Để tao suy nghĩ. |
| chat.d3.khoa.hy1 | Out | 08:30 | D2_KHOA = probably_not | Probably not. | Chắc không đi đâu. |
| chat.date.today | Date | | | TODAY | HÔM NAY |
| chat.d3.khoa.sys0 | Sys | 09:12 | | KHOA SENT A PHOTO | KHOA ĐÃ GỬI MỘT ẢNH |
| chat.d3.khoa.h1 | In | 09:12 | | remember this? you drew our homeroom teacher as a frog on the board | nhớ cái này không? mày vẽ cô chủ nhiệm thành con ếch trên bảng |
| chat.d3.khoa.h2 | In | 09:13 | | we cleaned the classroom for a week lol | hai đứa bị phạt trực nhật cả tuần lol |
| chat.d3.khoa.h3 | In | 09:15 | | whatever's going on with you, you don't have to tell me | có chuyện gì thì mày không cần kể đâu |
| chat.d3.khoa.h4 | In | 09:15 | | just don't disappear completely ok | chỉ đừng biến mất luôn là được |

Step 0:

| Key | EN | VI |
|---|---|---|
| chat.d3.khoa.s0.c0 → `wont_disappear` | Thanks, man. I won't. | Cảm ơn mày. Tao sẽ không biến mất đâu. |
| chat.d3.khoa.s0.c0.r0 | ok. holding you to that | ok. tao nhớ đấy |
| chat.d3.khoa.s0.c0.r1 | reunion's on the 18th btw | họp lớp ngày 18 nha |
| chat.d3.khoa.s0.c1 → `im_fine` | I'm fine. | Tao ổn. |
| chat.d3.khoa.s0.c1.r0 | ok | ừ |
| chat.d3.khoa.s0.c1.r1 | you always say that | lúc nào mày cũng nói thế |
| chat.d3.khoa.s0.c1.r2 | i'm still here though | nhưng tao vẫn ở đây |

### Vy (D3_VY) — history already written; make h2 conditional, add the replies

| Key | Kind | If | EN | VI |
|---|---|---|---|---|
| chat.d3.vy.h2 | Out | D1_VY = replied_tired | yeah. just tired. *(exists)* | ừ. chỉ hơi mệt. *(exists)* |
| chat.d3.vy.h2b | Out | D1_VY = replied_lol | lol | lol |

Step 0 replies (choices already exist):

| Key | EN | VI |
|---|---|---|
| chat.d3.vy.s0.c0 → `replied_thanks` | thank you. *(exists)* | cảm ơn. *(exists)* |
| chat.d3.vy.s0.c0.r0 | !!! | !!! |
| chat.d3.vy.s0.c0.r1 | it was just instant porridge with extra steps | chỉ là cháo gói nấu thêm tí thôi |
| chat.d3.vy.s0.c0.r2 | leave the bowl outside, i'll get it friday | để cái tô ngoài cửa nha, thứ sáu tớ qua lấy |
| chat.d3.vy.s0.c1 → `replied_stop` | please stop coming. *(exists)* | đừng đến nữa. *(exists)* |
| chat.d3.vy.s0.c1.r0 | ok. | ok. |
| chat.d3.vy.s0.c1.r1 | i won't knock anymore. | tớ sẽ không gõ cửa nữa. |
| chat.d3.vy.s0.c1.r2 | but if you ever want me to, just say so. i'll come. | nhưng nếu có lúc nào cậu muốn, cứ nói. tớ sẽ đến. |

Typing delay before `chat.d3.vy.s0.c1.r0`: about 6 seconds (longer than normal).

### The Truth — Morning 3 (replace day3.talk1–3 with talk1–7)

| Key | EN | VI |
|---|---|---|
| day3.talk1.line | Last night. | Đêm qua. |
| day3.talk1.reply1 | Don't. | Đừng. |
| day3.talk1.reply2 | ... | ... |
| day3.talk2.line | He's heavier now, isn't he? He takes up more of the bed every night. | Hắn nặng hơn rồi, phải không? Mỗi đêm hắn lại chiếm thêm một chút giường. |
| day3.talk2.reply1 | He's always been there. | Hắn lúc nào chẳng ở đó. |
| day3.talk2.reply2 | I don't want to talk about him. | Tôi không muốn nói về hắn. |
| day3.talk3.line | Your mother dreamt about you. She heard you laugh in her sleep. When did you last laugh awake? | Mẹ cậu mơ thấy cậu. Trong mơ bà nghe thấy cậu cười. Lần cuối cậu cười lúc tỉnh là khi nào? |
| day3.talk3.reply1 | I don't remember. | Tôi không nhớ. |
| day3.talk3.reply2 | Leave her out of this. | Đừng lôi mẹ tôi vào. |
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
