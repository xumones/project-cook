# Project Cook — โครงสร้างโค้ด

เอกสารนี้อธิบายว่าโค้ดแบ่งเป็นส่วนไหนบ้าง แต่ละส่วนทำอะไร และถ้าจะเพิ่มของใหม่ต้องทำที่ไหน กฎสั้นๆ ที่ต้องทำตามทุกครั้งอยู่ใน `.agents/AGENTS.md`

ภาพรวมของเกม: ลูปแบบ Tarkov × Monster Hunter คือเตรียมตัวที่บ้าน → ออกไปหาวัตถุดิบในแมพที่สร้างจากห้อง → กลับบ้านมาทำอาหาร เนื้อเรื่องเดินผ่านบทสนทนากับ NPC

---

## 1. ฉาก (Scene)

```
[MainMenu]  ฉากแรกของเกม ปุ่ม Play/Exit ผ่าน SceneFlow (Play = โหลด Core แบบ Single)
        │
[Core] โหลดค้างตลอดเกม
  Systems: GameModeManager, CursorManager, LocationLoader, QuestLog, SaveService, InputContextSwitcher,
           CutscenePlayer, CutsceneScheduler
  ผู้เล่น กล้อง UI หลัก (GameCanvas) บทสนทนา EventSystem
        │ LocationLoader สลับพื้นที่
[Home]      บ้าน ทำมือ save ได้ ออกไปแล้วถูกซ่อนไว้ (ไม่ปลด) ของในบ้านจึงอยู่ครบ
[TestArea]  พื้นที่ทดสอบสำหรับ dev ปิดได้ที่ GameData/Dev/DevSettings
[Raid ...]  (อนาคต) แมพที่สร้างจากห้อง ไม่ save
```

- หนึ่งพื้นที่ = หนึ่งฉาก + หนึ่ง `LocationSO` (`GameData/Locations/`) ในนั้นมีช่องติ๊ก **Keep Loaded** (ออกไปแล้วซ่อนไว้), **Dev Only** และ **Is Outside** (ข้างนอก: ไม่ save และของที่เกิดที่นี่ติดป้าย FoundOutside)
- ฉากพื้นที่จะเป็นฉากหลัก (Active Scene) เสมอ ของที่สร้างตอนเล่นจึงไปอยู่ในพื้นที่ และแสงกับท้องฟ้ามาจากพื้นที่
- object ในฉากหนึ่งอ้างถึง object ในอีกฉากไม่ได้ (Unity ไม่รองรับ) ให้หาผ่าน Singleton ใน Core แทน
- **กด Play ใน Editor** จากฉากพื้นที่ไหนก็ได้ `CoreSceneBootstrap` จะเปิด Core เพิ่มให้ก่อนเข้า Play แล้วปิดคืนเมื่อหยุด ไม่ต้องบันทึกฉากก่อนกด Play ยกเว้นกด Play จาก MainMenu ซึ่งเดินแบบเกมจริง (ปุ่ม Play โหลด Core เอง)
- ฉาก MainMenu ห้ามมี script เกมที่หา Singleton ของ Core เพราะตอนอยู่เมนู Core ยังไม่ถูกโหลด

## 2. Assembly (กล่องโค้ด)

แต่ละกล่องอ้างถึงได้เฉพาะกล่องที่อยู่ชั้นล่างกว่า ถ้าเผลออ้างกลับขึ้นไป Unity จะ compile ไม่ผ่าน

```
Cinematics ─────► NPC, Quests, Dialogue, Player, Core
UI ─────────────► Inventory, Items, Player, Core
NPC ────────────► AI, Quests, Cooking, Inventory, Dialogue, Items, Core
Quests ─────────► Cooking, Inventory, Dialogue, Items, Core
Cooking ────────► Stations, Player, Items, Core
Stations ───────► AI, Player, Music, Inventory, Items, Core
Music ──────────► Inventory, Items, Core
Inventory ──────► Items, Core
Dialogue ───────► Core
Items, Player ──► Core
Core               (ไม่รู้จักระบบเกมใดเลย)
AI                 (ไม่รู้จักกล่องใดเลย แม้แต่ Core จึงยกไปใช้กับตัวละครอื่นได้)
Editor ─────────► AI, Stations, Items, Core (เครื่องมือใน Editor เท่านั้น)
Tests.EditMode ─► AI, Cinematics, Quests, Cooking, UI, Music, Inventory, Items, Core
```

Stations อ้าง AI เพื่อบอกว่าสถานีที่ผู้เล่นใช้อยู่ไม่ว่าง (`IOccupancy`) ตัวละคร AI จะไม่เข้ามาใช้ซ้อน

## 3. ระบบหลัก

### โหมดเกมและปุ่ม
- `GameModeManager` เก็บโหมดเป็นชั้นซ้อนกัน (Exploring / Station / Dialogue / Inventory / Loading / Cutscene) เช่น เปิดกระเป๋าทับสถานี ปิดกระเป๋าแล้วกลับไปที่สถานี
- การซ้อนชั้นอยู่ใน `ModeStack` (class ธรรมดา มีเทส) ส่วน `GameModeManager` แค่ห่อและประกาศ `ModeChanged`
- เจ้าของที่เข้าโหมดต้อง `Exit` เองเสมอ ถ้าเจ้าของถูกทำลายโดยไม่ได้ออก (เช่น อยู่ในฉากที่ถูกปลด) `GameModeManager` จะตัดชั้นนั้นทิ้งและ log warning พร้อมชื่อเจ้าของ warning นี้แปลว่าเจ้าของคนนั้นมีบั๊กที่ต้องแก้ `CursorManager` ทำแบบเดียวกันกับคำขอปลดหรือซ่อนเคอร์เซอร์
- `InputContextSwitcher` เปิดชุดปุ่ม (action map) ตามโหมดบนสุด และเป็นที่เดียวที่เปิด/ปิดปุ่มได้

| โหมด | ชุดปุ่ม |
|---|---|
| Exploring | Gameplay, View, World |
| Station | Station, World |
| Dialogue | Dialogue, View |
| Inventory | Menu |
| Loading | – |
| Cutscene | Cutscene, View |

  ชุด Dev เปิดตลอด
- script อ่านปุ่มผ่าน `InputActionReference` + extension ใน Core ปุ่มในชุดที่ปิดอยู่จะอ่านได้ว่า "ไม่ได้กด" เอง
- ปุ่ม F (`PlayerInteractor`): เป้าที่ทำได้อย่างเดียวทำทันทีตอนกด (ใช้งานมาก่อนหยิบ) เป้าที่ทำได้สองอย่าง (`IInteractionRedirect` เช่น กระทะบนเตา) แตะ = ใช้งานสิ่งที่มันเป็นส่วนอยู่, กดค้าง (`holdTime`) = หยิบ เป้าเล็งแสดง `AimHint.UseOrPickUp` พร้อมวงนับเวลา

### ไอเทม
- `ItemDefinitionSO` = ข้อมูลประจำชนิด ส่วน `ItemInstance` = **ตัวตนของไอเทมหนึ่งชิ้น** ที่ติดตัวไปทุกที่ (บนพื้น / ในมือ / ในที่เก็บ) เก็บ Flags (เช่น FoundOutside) และสถานะของ component ด้วยรหัสคงที่
- `Item` (บน prefab) เป็นร่างในโลกของตัวตน ทำหน้าที่จดสถานะ (`Capture`) และคืนสถานะ (`Restore`) ให้ component ที่ implement `ISavableState`
- ความสามารถของไอเทมมาจาก component: `StorableItem` (เก็บเข้ากระเป๋าได้), `EquippableItem` (ถือได้), `BagItem` (สวมได้) ส่วน `ItemDefinitionSO.IsStorable` / `IsHoldable` บอกจากข้อมูลว่าชนิดนี้เก็บได้ไหม ถือได้ไหม ของชิ้นเดียวเป็นได้ทั้งสองแบบ
- ไอเทมอยู่ได้ 3 ที่ (`ItemLocation`): บนพื้น / ในมือ / ในภาชนะที่เป็นเจ้าของ (ภาชนะเป็นคน save และพาไปด้วย)
- เอาไอเทมออกจากฉากผ่าน `Item.Despawn` และย้ายฉากผ่าน `Item.MoveToScene` เท่านั้น ทั้งสองพาของข้างในไปด้วย
- `PlayerItemTransfer` เป็นทางเดียวที่ของย้ายระหว่างโลกกับตัวผู้เล่น (กลไก): กด F = เข้ากระเป๋าก่อน เต็มแล้วจึงถือ, ทิ้ง = โยนตามฟิสิกส์จากหน้าตัวไปทางที่กล้องหัน ไม่คำนวณจุดตก, ขึ้นมือจากที่เก็บ (มือไม่ว่าง = ของในมือเข้าไปแทนที่), คืนของให้ผู้เล่น (`GiveBack`: กระเป๋า → มือที่ว่าง → ตกตรงตัว)
- คำสั่งของผู้เล่น (ถือ เก็บ สวมกระเป๋า ทิ้ง) อยู่ที่ `ItemActions` (`PlayerItemTransfer.Actions`) ที่เดียว แต่ละคำสั่งมี "ทำได้ไหม" กับ "ลงมือ" และรับของจากที่ไหนก็ได้ผ่าน `ItemSource` (ที่เก็บ / มือ / กระเป๋าที่สวม) การลาก เมนูคลิกขวา และปุ่มลัดในอนาคตเรียกชุดเดียวกัน ห้าม UI เรียกกลไกใน `PlayerItemTransfer` ตรง
- หน้าต่างกระเป๋า: ปลายทางของการลากทุกชนิด (ตาราง ช่องมือ ช่องกระเป๋า พื้นที่ว่าง) implement `IItemDropTarget` ตัวคุมการลากไม่รู้ว่าปลายทางคืออะไร ปล่อยบนพื้นที่ว่างระหว่าง panel (`DropArea` + `DropZoneView`) = ทิ้ง ปล่อยบนส่วนของ panel ที่ไม่รับของ = ไม่เกิดอะไร เมนูคลิกขวา (`ContextMenuView`) แสดงเฉพาะตัวเลือกที่ทำได้ตอนนี้จาก `ItemActions.CollectOptions`

### หน้าจอ panel (Tab)
- ทุกอย่างบนหน้าจอกระเป๋าเป็น panel บนตาราง 32×9 ช่องที่เลื่อนซ้ายขวาได้ ตรรกะการวางอยู่ใน `PanelLayout` (class ธรรมดา มีเทส) `PanelWorkspace` เป็นตัวกลาง (Mediator) panel ไม่รู้จักกัน
- panel หนึ่งอัน = `PanelView` (กรอบ หัว เมนู ⋯) + component เนื้อหาที่มีอยู่แล้ว ไม่มีคลาสต่อชนิด panel ลากมุมปรับขนาดได้เฉพาะ panel ที่มี `PanelResizeHandle`
- ที่เก็บในโลกส่ง prefab ของ panel มากับ `RequestOpen` (ตู้ = `Panel_Loot`, ร้าน = `Panel_Shop`, กล่องให้ของ = `Panel_Handover` ที่มี `PanelConfirmButton`) ไม่ส่ง = ใช้ panel ตั้งต้น panel พวกนี้และหน้าต่างมุมมองเปิดต่อขวากระเป๋า panel ทางขวาเลื่อนหลบแล้วกลับที่ตอนปิด
- หน้าต่างมุมมอง (`Panel_view`): panel ใส ข้างในว่าง มองทะลุเห็นภาพจากกล้องที่ใช้อยู่ (เดินปกติหรือในสถานี) กล้องไม่ถูกขยับ เปิดเฉพาะตอนกด Tab แล้วมีจุดวางที่เอื้อมถึง (`PlayerReach.AnyReachable`) ผู้เล่นย้ายและลากมุมปรับขนาดได้ ขนาดที่ปรับไว้ใช้ต่อครั้งหน้า
- ตารางทุกตารางใช้ `Prefabs/UI/ItemGrid.prefab` ตัวเดียว ช่องในตารางเดียวกันชิดกัน แต่ละตารางมีกรอบของตัวเอง
- โน้ตเควสยังแปะกระดานไม่ได้ (`IPlacementReceiver` ไม่มีคนเรียกแล้ว) รอแก้พร้อมกระดานเควส
- `EquipmentManager` ถือของสองมือ เลือกมือได้ และสลับมือได้ (`SwapHands`) ตอนย้ายมือไม่เริ่มสถานะถือใหม่ ค่าฟิสิกส์และ Layer เดิมจึงไม่ถูกจดทับ

### จุดวาง (Placement)
- ทุกที่ที่ต้องวางของให้ตรงจุด (ที่วางจาน ในกระทะ บนจาน และปริศนาในอนาคต) ใช้ `PlacementPoint` ตัวเดียว เลือกชนิด: `Exact` = ชิ้นเดียว ลงตรงท่าของจุด, `Loose` = หลายชิ้น ยิงเส้นหาผิวจริงแล้วเกิดเหนือผิวนิดเดียวให้ตกลงเอง
- รับของตามป้าย `ItemTagSO` บน `ItemDefinitionSO` ไม่ใช่ตามชนิดไอเทม จุดที่ไม่ตั้งป้ายไม่รับอะไรเลย ว่างหรือไม่เช็คจากฟิสิกส์ทุกครั้ง ไม่จำไว้
- จุดวางแค่บอกตำแหน่ง คนสร้างของลงฉากคือ `PlayerItemTransfer` และคำสั่ง "วาง" อยู่ใน `ItemActions` เหมือนคำสั่งอื่น
- วางของได้ทุกโหมด ไม่ต้องเข้าสถานี: เครื่องหมายบนจอ (`PlacementMarkerLayer` / `PlacementMarkerView`) ขึ้นตอนลากของ เฉพาะจุดที่รับของนั้น เอื้อมถึง และอยู่ในหน้าต่างมุมมอง "เอื้อมถึง" ตัดสินที่ `PlayerReach` บนตัวผู้เล่นที่เดียว = จุดอยู่ในโลก (จุดบนของที่ถืออยู่ไม่นับ `PlacementPoint.IsInWorld`) ห่างจากอก (`chestHeight` เหนือเท้า) ไม่เกิน `reach` ไม่มีอะไรใน `occluders` บังระหว่างกล้องกับจุด และอยู่ในภาพ ระบบอื่นที่ต้องรู้ว่ามือถึงไหมให้ถามที่นี่ จุดวางใหม่ (ปริศนา ฯลฯ) จึงไม่ต้องจัดกล้อง
- ผิวรับของที่บาง (ก้นกระทะ) ต้องให้ของเกิดใกล้ผิว (`dropHeight` เล็ก) และวัตถุดิบใช้ `ContinuousSpeculative` เพราะกระทะเป็น kinematic ที่ขยับได้
- ภาชนะที่เป็นไอเทม (กระทะ) ใช้ `SeatedCollider`: วางบนจุด `Exact` ที่รับมัน = ดูดเข้าท่าของจุด ล็อกนิ่ง ใช้ MeshCollider ผิวโมเดล + วัสดุน้ำมัน (Unity ให้ collider เว้าอยู่ได้แค่กับของที่ล็อกนิ่ง), อยู่ที่อื่น = ตกได้ ใช้กล่องหยาบ ระหว่างวางบนจุดนับเป็นส่วนของสถานีเจ้าของจุด
- หัวเตา (`StoveBurner`) และสถานี (`Station.seat`) ถามจุดวางทุกครั้งว่ามีอะไรวางอยู่ ไม่ผูกภาชนะตายตัว ภาชนะที่มีของอยู่เก็บเข้ากระเป๋าไม่ได้

### ที่เก็บ (Grid inventory)
- `ItemStorage` → `ItemGrid` → `InventoryItem` (ตำแหน่ง + ตัวตน) เป็น class ธรรมดาทั้งหมด ส่วน UI แค่ฟัง event `Changed`
- กฎพิเศษของที่เก็บแต่ละแบบ (เช่น ร้านค้า) ใส่ผ่าน `IStorageRules` ของจากมือเข้าที่เก็บทั่วไปได้เฉพาะของที่เก็บได้ ของที่ถือได้อย่างเดียว (จาน) เข้าได้เฉพาะที่เก็บที่ตั้ง `AcceptsHeldItems`
- เปิดหน้าต่างที่เก็บผ่าน `ItemStorage.RequestOpen` ใส่ปุ่มยืนยันและสิ่งที่ทำตอนปิดหน้าต่างได้ (กล่องให้ของใช้ทั้งสองอย่าง)

### การทำอาหาร
- `CookingProgress` (class ธรรมดา) เก็บเวลาทอดแต่ละด้าน แล้วตัดสินสถานะ ดิบ → กำลังสุก → สุก → ไหม้
- `IngredientInstance` หาว่าด้านไหนแตะกระทะ แล้วส่งความร้อนต่อให้ `CookingProgress`
- ภาชนะ (`FoodContainer` และลูก) ส่งความร้อนให้วัตถุดิบที่อยู่ข้างใน trigger เป็นแค่ตัวแจ้งว่ามีของเข้าหรือออก รายการในภาชนะคือความจริงหนึ่งเดียว
- **ภาชนะเสิร์ฟ (`ServingFoodContainer`) เป็นเจ้าของอาหาร:** จดอาหารทุกชิ้น (ตัวตน + ตำแหน่งบนภาชนะ) ลงตัวตนของภาชนะ แล้วสร้างคืนเมื่อภาชนะถูกสร้างคืน ตอนถือ อาหารถูกยึดไว้ และจดตำแหน่งจากท่าที่ยึดไว้ ภาชนะที่เป็นข้อมูลอยู่ (เช่นในกล่องให้ของ) อ่านอาหารออกได้ด้วย `TryTakeContents`
- `DishEvaluator` ให้คะแนนจาก `IngredientSnapshot` (ข้อมูลสรุปของวัตถุดิบ สร้างจากข้อมูลได้ด้วย `TryFrom`) จึง test ได้โดยไม่ต้องมีวัตถุในฉาก ส่งหลายจานพร้อมกัน `EvaluateBest` เอาจานที่ดีที่สุดตามจำนวนที่ขอมาเฉลี่ย จานที่ขาดนับเป็น 0

**โครง prefab ของวัตถุดิบ:** วัตถุดิบหนึ่งหน่วย (นับ / สุก / เข้าสูตร) = `IngredientInstance` หนึ่งตัวที่ root มีชิ้นฟิสิกส์ได้ 1..N ชิ้น ทุกระบบอ่านชิ้นจาก `IngredientInstance.Bodies` ห้ามหา `Rigidbody` เอง

```
<ingredient>-pf      IngredientInstance + IngredientVisuals + Item     ← ตัวตน
 ├─ piece_1          MeshRenderer + Collider + Rigidbody               ← ชิ้นฟิสิกส์
 └─ piece_N          ...
```

- วัตถุดิบชิ้นเดียว: root มี Rigidbody + Collider เองได้ (root = ชิ้นเดียว)
- วัตถุดิบหลายชิ้น (หั่น / เต๋า): **ห้าม** มี Rigidbody หรือ Collider ที่ root เพราะ Rigidbody ซ้อนกันจะสู้กันเอง (`IngredientInstance.Awake` จะ log error ให้)
- ชิ้นลูกห้ามมี `IngredientInstance` / `IngredientVisuals` ของตัวเอง ไม่งั้นจะถูกนับเป็นวัตถุดิบเพิ่มอีกหนึ่งหน่วย
- รูปแบบต่างกัน (ทั้งชิ้น / หั่นเต๋า / บด) = `IngredientDataSO` คนละตัว แต่ละตัวมี prefab ของตัวเอง ไม่ต้องเพิ่ม enum

### สถานี
- จุดที่ผู้เล่นเข้าไปใช้งานแล้วกล้องล็อก (กระทะบนหัวเตา `PanSpot`, PrepStation, เครื่องเล่นแผ่น) ใช้ `Station` ห้าม copy ตรรกะกล้อง / โหมด / ปุ่มออกไปเขียนซ้ำ ไม่มีมุมรวมหรือสถานีซ้อนแล้ว เตาเองไม่ใช่สถานี แค่ให้ความร้อน ปุ่มไฟหมุนจากมุมมองปกติ (`StoveKnob` + `PlayerTurner`)
- สถานีที่มีภาชนะวาง (กระทะ) ตั้ง `seat` = จุดวางที่เป็นลูกของสถานี โมดูลของของบนจุด (`PanController`) ทำงานพร้อมสถานี และแตะ F ที่ของบนจุด = เข้าสถานีนี้ (`SeatedCollider` หาสถานีจากแม่ของจุด)
- ของที่เปิด/ปิดตามการเข้า-ออก (UI, controller, เสียง) ทำเป็น `IStationModule` แล้ววางเป็นลูกของสถานี `Station` จะเก็บเองโดยไม่ต้องรู้จักมันโดยตรง
- UI ของสถานีมี Canvas ของตัวเองอยู่ใต้สถานี (เช่น `Discplayer/DiscPlayerCanvas`) เพราะ object อ้างข้ามฉากไม่ได้
- กด F เข้าสถานีได้จาก collider ใดก็ได้ใต้สถานีที่อยู่ใน layer ที่เล็งได้ สถานีที่ไม่มีจุดวางควรมีกล่องเล็งของตัวเอง ไม่ใช่ให้ผู้เล่นหาปุ่มเล็กๆ

### เพลง (Music)
- แผ่นเพลง (`DiscSO`) สืบทอด `ItemDefinitionSO` เป็นทั้งไอเทมและเพลง ทุกแผ่นใช้ prefab `disc-pf` ร่วมกัน เพราะ `Item.Definition` ยึดชนิดจากตัวตนก่อนค่าใน prefab เพิ่มเพลง = สร้าง `DiscSO` (ตั้งรหัสและ prefab) แล้ว Refresh `ItemDatabase` ไฟล์เสียงต้องตั้ง Streaming
- `MusicLibrary` (Core, มีส่วน save) ถือ `DiscCollection` ใส่แผ่นแล้วอยู่ถาวร ซ้ำไม่ได้ ต้องใส่ก่อนถึงเล่นได้
- `MusicPlayback` (class ธรรมดา มีเทส) คือเครื่องเล่นหนึ่งเครื่อง: เพลงไหน เล่นอยู่ไหม วนแบบไหน อ่านรายการคลังสด `MusicSpeaker` ต่อเข้ากับ `AudioSource` จริง และเล่นต่อจากเดิมเมื่อฉากที่ถูกซ่อนกลับมา
- เครื่องในห้อง (`Prefabs/Stations/DiscPlayer`) เป็น prefab ไม่อ้างของในฉาก เล่นตลอดและได้ยินเฉพาะในระยะของ `AudioSource` หน้าจอเป็นของสถานีเอง (`DiscPlayerUI`) เต็มจอ ไม่อยู่ในพื้นที่ panel: ซ้ายเห็นเครื่องจริงผ่านกล้องสถานีกับแถวควบคุม (`SongTimeBar` ใช้ซ้ำกับเครื่องอื่นได้) ขวาเป็นชั้นปก (`DiscShelfView`) ปุ่มใส่แผ่นขึ้นเมื่อพกแผ่นใหม่ `DiscPlayerVisual` หมุนแผ่นและเปลี่ยนปก ของใต้ `DraftVisual` เป็นของชั่วคราว โมเดลจริงยังอยู่ในฉาก Home ตัวในบ้านเป็นตัวทดสอบ จะย้ายไปห้องที่สุ่มเกิดข้างนอก

### ช่องข่าวกลาง
- `MessageBus<T>` ใช้ประกาศว่า "เกิดอะไรขึ้น" ข่าวที่มีตอนนี้: `ItemCollected`, `DialogueStarted`, `DialogueBeatStarted`, `DialogueOptionSelected`, `DialogueEnded`, `WorldEventTriggered`, `QuestStarted`, `QuestCompleted` ส่วนการสั่งให้ทำอะไร ให้เรียกเมธอดตรงๆ
- `DialogueEnded` ถูกส่งก่อนออกจากโหมด Dialogue ระบบที่รอให้คุยจบจึงเปิดคำขอทันก่อนเกมกลับไปเดินสำรวจ

### บทสนทนา
- `DialogueRunner` คุมลำดับการคุยและอ่านปุ่ม (Dialogue: Submit = F, Navigate = W/S, Leave = Q/Esc) ส่วน `DialogueUI` แสดงผลอย่างเดียว บทพูดใน cutscene ใช้หน้าต่างเดียวกันผ่าน `PlayLine` (Leave ไม่มีผล)
- หน้าต่างคือพื้นล่างไล่ดำ (`Image/Dialogue/DialogueFade.png`) ไม่มีกรอบ เฟดเข้าออกด้วยเวลาจริง หัวมีชื่อ + ตำแหน่ง (`NPCProfileSO.Title` ว่าง = ไม่แสดง) พื้นไล่ดำสูงคงที่
- ประโยคยาวแบ่งหน้าตามความสูงของกล่อง Line (TMP Page) ทุกจุดที่พิมพ์จบจะขึ้นเครื่องหมายให้กดต่อแล้วรอ F (หน้าถัดไป / ปิด / เปิดคำตอบ) คำตอบไม่ขึ้นเองตอนพิมพ์จบ ผู้เล่นจึงคุมจังหวะเองและข้อความไม่ขยับระหว่างอ่าน
- แถบล่างแบ่งสองฝั่ง: ซ้าย (`LeftArea`) = ชื่อ + ตำแหน่ง + ประโยค, ขวา = รายการคำตอบ สัดส่วนตั้งที่ `DialogueUI.split` (ตั้งต้น 0.7) ประโยคไม่ขยับเลย เปิดคำตอบ = รายการเลื่อนเข้ามาจากขวาพร้อมค่อยๆ ปรากฏ เลือกแล้วรายการจางหาย
- คำตอบแสดงเต็มประโยค ยาวก็ขึ้นบรรทัดใหม่ ไม่ย่อ รายการสูงเกิน Viewport จะเลื่อนตามข้อที่เลือกพร้อมขอบจาง ต้องเลื่อนไฮไลต์ก่อนยืนยัน ข้อที่เลือกค้างไฮไลต์ `confirmDelay` ก่อนทำงาน
- ไอคอนมาจาก `DialogueOption.Kind`: Speech ไม่มีไอคอน, Quest / Give / Shop / Leave ใช้ภาพที่ตั้งใน `DialogueUI` ช่องว่าง = ไม่มีภาพแต่ยังกันที่ไว้

### เควส
- `QuestLog` (Core) เป็นเจ้าของเควสทั้งหมด: รับข่าวเพื่อเดินความคืบหน้า จ่ายรางวัล และเริ่มเควสที่ตั้ง Start Item / Start Event ไว้ให้เอง
- เนื้อหาเควสมาจาก `IQuestDefinition` ได้สองแบบ: `QuestSO` (เนื้อเรื่อง ทำครั้งเดียว) และ `IngredientOrder` (เควสสุ่มของ NPC ทำซ้ำได้)
- เป้าหมาย 4 แบบ: `ServeDishObjectiveSO`, `CollectItemObjectiveSO`, `ReachLocationObjectiveSO`, `TalkToObjectiveSO` ความคืบหน้าเก็บใน `ActiveQuest` ไม่เก็บใน asset
- `NPCQuestGiver` เป็นแค่ทางเข้าในบทสนทนา ส่วน `QuestNote` คือโน้ตที่ผูกกับเควสด้วยรหัสของ `ActiveQuest`
- **เสิร์ฟอาหาร:** ผู้รับหนึ่งคนรอเควสอาหารได้ทีละเรื่อง `QuestLog.TryServe` ให้คะแนนอาหารทุกจานที่ส่งมาในครั้งเดียว (`Dish Count` = จำนวนจานที่ต้องส่งพร้อมกัน) ได้ F แล้ว NPC รับของไปแต่เควสยังค้าง

### การให้ของ
- NPC ที่เกี่ยวกับเควสมี `NPCHandover` (มากับ `HandoverBox`) NPC ที่แค่พูดในฉากไม่ต้องใส่ ตัวเลือก "ให้ของ" เปิดกล่อง 4×4 คู่กับกระเป๋า ผู้เล่นลากของใส่ (รวมของในมือ) แล้วกดยืนยัน ปิดโดยไม่ยืนยัน = ของกลับไปหาผู้เล่น
- ยืนยันแล้ว: ภาชนะกลับไปหาผู้เล่น อาหารข้างในไปให้เควสอาหารของ NPC คนนั้น ของอื่น (รวมวัตถุดิบที่ไม่ได้ใส่ภาชนะ) เป็นของขวัญ แล้วกลับเข้าบทสนทนาโดย NPC พูดตามผล (`DialogueRunner.Begin` แบบมีประโยคเปิด)
- ประโยคขอบคุณตั้งใน `NPCProfileSO` ช่อง Gift Thanks ว่างไว้ = ใช้ประโยคกลางของ `NPCHandover`

### NPC
- `NPCCharacter` คือตัว NPC: คุยด้วยได้เสมอ ความสามารถอื่นมาจาก component ลูกของ `NPCCapability` ที่ใส่เพิ่มบน GameObject เดียวกัน (`NPCChat`, `NPCMerchant`, `NPCQuestGiver`, `NPCHandover`) แต่ละตัวเติมตัวเลือกของตัวเองลงเมนูคุยใน `BuildOptions` เพิ่มความสามารถใหม่จึงไม่ต้องแก้ตัว NPC
- `NPCCharacter` เป็นที่เดียวที่ตัดสินว่า "กำลังคุยกับ NPC ตัวนี้" (`InConversation`, `ConversationStarted`, `ConversationEnded`) คุยจบนับตอนผู้เล่นกลับไปเดินสำรวจ ไม่ใช่ตอนหน้าต่างคุยปิด เพราะร้านค้าและกล่องให้ของเปิดต่อจากบทสนทนา component ของ NPC ที่ต้องรู้เรื่องนี้ให้ฟังจากตรงนี้ ห้ามจำเอง

### AI ของตัวละคร
ชีวิตประจำวันของ NPC (กิน พัก เล่น กลับจุดประจำ) อยู่ในกล่อง AI ซึ่งไม่รู้จักระบบเกมอื่นเลย ส่วนที่ต่อกับเกมอยู่ในกล่อง NPC

```
Sensor ──► AgentMemory ──► GoalSelector ──► GoalPlanner ──► PlanExecutor
(มองหาของ)  (สิ่งที่เชื่อ)     (เลือกเป้าหมาย)    (เลือกของ + GOAP)   (ลงมือทีละขั้น)
                 ▲                                                  │
                 └────────────── AgentBrain ร้อยทุกชั้น ◄────────────┘
```

- `AgentBrain` สมองกลาง ไม่มีตรรกะของตัวเอง แค่ร้อยชั้นเข้าด้วยกันและเก็บประวัติให้หน้า debug ทุกชั้นเป็น class ธรรมดาที่เทสได้
- **ตัดสินใจ** (`GoalSelector`): แบบ Dual Utility คือดูชั้นความสำคัญ (`AIGoalSO.Rank`) ก่อน แล้วค่อยเทียบคะแนนในชั้นนั้น คะแนนมาจากเส้นโค้งของมาตรวัดคูณกัน เป้าหมายที่ทำอยู่ได้คะแนนเพิ่ม (inertia) กันสลับไปมา
- **วางแผน** (`GoalPlanner` + `GoapPlanner`): เลือกของที่จะใช้ก่อน แล้วหาลำดับการกระทำที่ถูกที่สุดด้วย GOAP บนข้อเท็จจริงจริง/เท็จไม่เกิน 64 ข้อ (`WorldState`) ของที่เลือกถูกจองไว้ ตัวอื่นใช้ไม่ได้
- **ลงมือ** (`PlanExecutor`): ทำทีละขั้น หยุดชั่วคราวแล้วทำต่อได้ ขั้นไหนล้มเหลวทิ้งทั้งแผนแล้วคิดใหม่
- **มาตรวัด** (`MeterSO`, 0–100): Need (อิ่ม พลังงาน สนุก ลดเองตามเวลา ตัวละครเติมเองได้), Want (ความอยาก เพิ่มเอง ต้องมีคนอื่นเติมให้ เช่น ผู้เล่นทำอาหารให้), Feeling (หงุดหงิด เพิ่มเมื่อพลาด แล้วจางเอง)
- **ความมั่นคง** (`Wellbeing`): ค่ากลางว่าชีวิตตอนนี้โอเคแค่ไหน ใช้ปรับจังหวะ (เดินเร็วช้า คิดถี่ห่าง) และความไม่สมบูรณ์ ห้ามใช้เลือกเป้าหมาย
- **ความไม่สมบูรณ์** (`ImperfectionRoller`): เลือกแค่พอใช้ได้ เชื่อผิดเพราะข้อมูลเก่า และลืมกลางคัน ใช้ตัวสุ่มที่ตั้งเมล็ดได้ (`AgentBrain.seed`) ดีบักแล้วได้ผลซ้ำเดิม
- **ของที่ AI ใช้ได้** (`SmartObject`): ประกาศว่าช่วยมาตรวัดไหนเท่าไหร่แบบ The Sims มีจุดยืนใช้และเวลาใช้ ถ้า GameObject เดียวกันมี `IOccupancy` (เช่น `Station`) ตอนผู้เล่นใช้อยู่จะถือว่าไม่ว่าง
- **เวลา** (`AITime`): นาฬิกาของ AI แยกจากเวลาเกม หน้า debug เร่งหรือหยุด AI ได้โดยไม่แตะ `Time.timeScale`
- **ต่อกับ NPC** (`NPCBrain`): หยุดตอนเริ่มคุย ยืนรอ `afterTalkWaitSeconds` หลังคุยจบ แล้วทำแผนเดิมต่อหรือคิดใหม่ และหายอยากเมื่อเควสของ NPC ตัวนั้นจบ ความสามารถอ่านใจ NPC ได้ผ่าน `INPCMind` อย่างเดียว (อ่านอย่างเดียว และ NPC ที่ไม่มีสมองต้องทำงานได้แบบเดิม) **ห้ามใช้ความรู้สึกของ NPC ลงโทษผู้เล่น** (ราคา รางวัล ปฏิเสธบริการ)
- **save** (`NPCLifeSave`): มาตรวัด ความมั่นคง และตำแหน่ง ไม่ save แผนที่ทำค้าง โหลดแล้วคิดใหม่
- ข้อมูลอยู่ที่ `GameData/AI/` (Profiles, Goals, Actions, Facts, Meters) นิสัยของตัวละครหนึ่งตัวรวมอยู่ใน `AIProfileSO`
- หน้า debug: **Window → Project Cook → Agent Debug** ดูทุกชั้นของตัวละครทีละตัว พร้อมเหตุผลที่เลือกทำ เร่งหรือหยุดเวลา AI และสั่งให้พลาดหรือลืมเพื่อทดสอบ

### Cutscene
แยก 3 หน้าที่ไม่ปนกัน (วิธีทำฉากทีละขั้นอยู่ที่ `docs/CUTSCENE_GUIDE.md`)
- **เล่นเมื่อไหร่** — `CutsceneScheduler` (Core) ฟังข่าว `WorldEventTriggered`, `QuestStarted`, `QuestCompleted`, `DialogueEnded` เทียบกับตัวกระตุ้นของ `CutsceneSO` และเงื่อนไข "ต้องจบเควสเหล่านี้ก่อน" แล้วเปิด "คำขอ" ไว้ใน `CutsceneQueue` คำขออยู่จนกว่า cutscene จะเล่นจบจริงและลง save ด้วย (ตัวกระตุ้นเกิดครั้งเดียว ทิ้งคำขอแล้ว cutscene จะหายไปเลย) เล่นได้เมื่ออยู่โหมด Exploring และ Stage ของมันอยู่ในฉากที่เปิด
- **เล่นยังไง** — `CutscenePlayer` (Core) ประตูเดียวเข้าออก: โหมด Cutscene, ภาพเข้าออก (Blend / Fade / Cut), หยุดเวลาทั้งเกมเมื่อเป็นชนิด Full, ปุ่ม Enter ค้างเพื่อข้าม, และผลตอนจบ ดูจบกับกดข้ามผ่าน `Finish` ทางเดียวกัน ผลจึงเหมือนกันเสมอ
- **เล่นอะไร** — `CutsceneStage` + `PlayableDirector` ในฉากพื้นที่ ถือ Timeline กล้อง และนักแสดง แถวกล้องของ Timeline ถูกผูกกับ Brain ใน Core ตอนเริ่มเล่น
- ข้อมูลอยู่ใน `CutsceneSO` (รหัส, ตัวกระตุ้น + รหัส, เควสที่ต้องจบก่อน, เล่นครั้งเดียว, ชนิด, ภาพเข้าออก, หันกล้องได้ไหม, ข่าวตอนจบ) ข่าวตอนจบส่งเป็น `WorldEventTriggered` เควสจึงเริ่มต่อจาก cutscene ได้โดยไม่ต้องรู้จักระบบนี้
- บทพูดใน cutscene: แถว `DialogueLineTrack` + clip `DialogueLineClip` (ผู้พูด = `NPCProfileSO`, ข้อความ, รอกดไหม) `CutscenePlayer` ส่งบรรทัดให้ `DialogueRunner.PlayLine` และอ่านปุ่ม Cutscene/Advance เอง ถ้าบรรทัดยังไม่ถูกอ่านตอน clip จบ Timeline จะค้าง (ความเร็ว 0) จนกดไปต่อ clip ที่ต่อกันพอดีถูกต่อคิว ไม่แสดงทับกัน
- cutscene แบบสื่อ (`Content` = Video / Slides) ไม่ต้องมี Stage เล่นได้ทุกที่ แสดงผ่าน `MediaCutsceneView` (ใต้ GameCanvas ชั้นล่างสุด หน้าต่างคุยจึงอยู่บนภาพ) เข้าออกด้วยจอดำ หยุดเวลาและ `AudioListener.pause` เสมอ เสียงวิดีโอออกทาง AudioSource ที่ไม่สนการหยุดเสียง
- กล้องในบทสนทนาปกติ: `DialogueRunner` ประกาศ `DialogueBeatStarted` (Greeting / Response / Menu) แล้ว `DialogueShotDirector` (Core) เลือกมุมจาก `DialogueShotRig` ของผู้พูด (ลูกของ NPC) ด้วยการยก Priority (สายตาผู้เล่นเป็นมุมหลัก มุมอื่นใช้เฉพาะเมื่อ `DialogueOption.Shot` ของตัวเลือกที่กดขอ เมนูค้างมุมเดิม จบคุยกลับสายตาผู้เล่น) ระหว่างที่เป็นมุม NPC จะล็อกการหันกล้องของผู้เล่น `NPCFacing` หัน NPC หาผู้เล่นตอนเริ่มคุย มุมทั้งหมดจึงอยู่ฝั่งผู้เล่น (กฎ 180 องศา) ชื่อกล้อง `DialogueShot_CloseUp` / `DialogueShot_Medium` ถูกตั้งให้ตัดภาพในไฟล์ blends
- ภาพเลื่อนเข้าออกใช้เวลาและเส้นโค้งจาก `Main Camera Custom Blends` (กล้องผู้เล่น ↔ ANY) ปรับที่ไฟล์นั้นที่เดียว

### Save
- `SaveService` เขียนไฟล์ JSON ก้อนเดียว (มีเวอร์ชัน) ที่ `Application.persistentDataPath/save.json`
- save เฉพาะในพื้นที่ที่ไม่ใช่ข้างนอก: ตอนกลับถึงบ้าน, ทุก 30 วินาที, และตอนปิดเกม ถ้าตายหรือออกเกมระหว่างอยู่ข้างนอก จะกลับไปที่ save ล่าสุดในบ้าน
- ระบบที่มีข้อมูลถาวร implement `ISaveSection` แล้วลงทะเบียนตอน Start ข้อมูลจะถูกคืนให้ตอนลงทะเบียน (ส่วนของบ้านจึงคืนค่าเองตอนบ้านโหลดเสร็จ)
- รูปแบบไฟล์ (อ่านและเขียน JSON) อยู่ใน `SaveFileFormat` แยกจาก `SaveService` จึงเทสได้โดยไม่ต้องมีไฟล์จริง
- **ข้อมูลเดิมห้ามหายเพราะระบบเดียวพัง:**
  - เขียนลงไฟล์ชั่วคราวก่อนแล้วสลับเข้าแทนด้วย `File.Replace` ไฟล์จริงจึงมีอยู่เสมอ และได้ไฟล์ของรอบก่อนเป็น `save.json.bak`
  - ไฟล์ที่อ่านไม่ได้หรือเวอร์ชันไม่ตรง ถูกย้ายไปเก็บเป็น `save.json.unreadable-<วันเวลา>` (ไม่ถูกเขียนทับ) แล้วลองอ่าน `.bak` ต่อ ถ้าใช้ไม่ได้ทั้งคู่จึงเริ่มใหม่
  - ระบบที่ `Capture` พัง ใช้ข้อมูลล่าสุดที่ดีของระบบนั้นแทน ระบบที่ `Restore` พัง เก็บข้อมูลเดิมไว้ในไฟล์โดยไม่จดสถานะว่างทับจนกว่าจะเริ่มเกมใหม่
  - ระบบที่ถอนตัว (เช่น ฉากพื้นที่ถูกปลด) ข้อมูลล่าสุดที่ดียังถูกเขียนกลับทุกครั้ง
- เปลี่ยนรูปแบบข้อมูลของส่วนใดเมื่อมี save แล้ว ต้องอ่านข้อมูลแบบเก่าได้ด้วย หรือขึ้นเลข `Version` (ไฟล์เก่าจะถูกย้ายไปเก็บ ไม่หาย แต่ผู้เล่นเริ่มใหม่)
- ไอเทมอ้างถึงชนิดด้วยรหัสผ่าน `GameData/Resources/ItemDatabase` ส่วนวัตถุที่วางไว้ในฉากใช้ `PersistentId`
- ตอนพัฒนา save **ปิด** เป็นค่าเริ่มต้น กด **Backspace** เพื่อเริ่มบันทึก (มีป้าย SAVE ON ที่มุมจอ) เกมจริงที่ build ออกไป save เสมอ

---

## 4. มาตรฐานโค้ด

กฎที่โค้ดในโปรเจกต์ทำตามอยู่แล้ว โค้ดใหม่ให้ทำแบบเดียวกัน โค้ดเก่าที่ยังไม่ตรงให้แก้ตอนที่ต้องแก้ไฟล์นั้นอยู่แล้ว ไม่ต้องไล่แก้รวดเดียว

**การเข้าถึงระบบอื่น**
- ของใน Core เรียกของใน Core ด้วยกัน: ลากใส่ช่อง `[SerializeField]` แล้ว log error ใน `Awake` ถ้าว่าง (แบบ `PlayerItemTransfer`) จะได้เห็นจาก Inspector ว่าพึ่งอะไร
- ของในฉากพื้นที่เรียกของใน Core: ใช้ `Instance` ของ `SceneSingleton` เพราะวัตถุข้ามฉากอ้างกันตรงไม่ได้ เก็บไว้ในตัวแปรตอน `Start` ถ้าต้องถอนตัวทีหลัง และเช็ค null เสมอ
- ห้ามเพิ่ม DI container หรือ service locator อื่น

**การสื่อสาร**
- "เกิดอะไรขึ้น" → `MessageBus<T>` หรือ C# event "ให้ทำอะไร" → เรียกเมธอดตรง
- ผู้ฟังสมัครใน `OnEnable` และถอนใน `OnDisable` เสมอ
- ใครเข้าโหมด ขอปลดเคอร์เซอร์ หรือขอล็อกกล้อง ต้องคืนเองในวงชีวิตของตัวเอง ระบบตัดของที่ค้างให้ แต่ warning ที่ขึ้นคือบั๊ก

**การออกแบบ**
- ความสามารถเป็น component ที่ใส่เพิ่ม ไม่ใช่การสืบทอด (`StorableItem`, `EquippableItem`, `NPCCapability`, `IStationModule`) ของชนิดใหม่จึงเพิ่มได้โดยไม่แก้ของเดิม
- ตรรกะที่ตัดสินอะไรได้ให้อยู่ใน class ธรรมดาที่เทสได้ MonoBehaviour ทำหน้าที่ต่อกับฉากเท่านั้น (เช่น `CookingProgress`, `ModeStack`, `SaveFileFormat`, ทุกชั้นของ AI)
- การกระทำหนึ่งอย่างมีคำสั่งเดียว ทุกทางเข้า (ลาก เมนูคลิกขวา ปุ่มลัด) เรียกคำสั่งเดียวกัน คำสั่งบอกได้ว่า "ตอนนี้ทำได้ไหม" และ "ลงมือ"
- เริ่มจากโค้ดที่ง่ายที่สุด ใช้ design pattern เมื่อปัญหาเกิดขึ้นจริงแล้ว ไม่ใช่เผื่ออนาคต

**ข้อมูลและ save**
- รหัสที่ใช้เทียบกันด้วยข้อความ (รหัสไอเทม เควส NPC เหตุการณ์ ส่วนของ save) ห้ามเปลี่ยนหลังมี save และพิมพ์ผิดแล้วไม่มี error เตือน ต้องเช็คทั้งฝั่งส่งและฝั่งรับ
- `ISaveSection` ต้องรับข้อมูลที่ว่างหรือมาจากโค้ดรุ่นเก่าได้โดยไม่พัง

**การเขียน**
- comment สั้น ภาษาไทย บอก "ทำไม" เมื่อโค้ดไม่ได้บอกเอง ไม่เล่าซ้ำว่าโค้ดทำอะไร
- โค้ดที่ไม่มีใครเรียกให้ลบทิ้ง ไม่เก็บไว้เผื่อใช้
- เรื่องเดียวกันใช้ชื่อเดียวกันทั้งโปรเจกต์
- log ขึ้นต้นด้วย `[ชื่อคลาส]` เหตุการณ์ "ทำไม่ได้เพราะ..." ตอนพัฒนาใช้ `DevLog.Refused`
- แก้ตรรกะที่มีเทสอยู่แล้ว ให้รันเทส EditMode ทั้งชุดก่อนถือว่าเสร็จ ตรรกะใหม่ที่เป็น class ธรรมดาให้เพิ่มเทสด้วย

## 5. สูตรเพิ่มของใหม่

| อยากเพิ่ม | ทำ |
|---|---|
| ไอเทมชนิดใหม่ | สร้าง `ItemDefinitionSO` (รหัสไม่ซ้ำ + Prefab ที่มี `Item`) → กด Refresh ที่ `ItemDatabase` |
| สถานะที่ติดไปกับไอเทม | implement `ISavableState` บน component ของ prefab ด้วย `StateKey` คงที่ |
| พื้นที่ใหม่ | ฉากใหม่ + `LocationSO` + ใส่ใน Build Settings + เพิ่มใน `LocationLoader.locations` + วาง `LocationSpawn` + (ถ้า save ได้) วาง `LocationItems` |
| ไอเทมที่วางไว้ในพื้นที่ที่ save ได้ | ใส่ `PersistentId` ที่ตัวในฉาก (ห้ามใส่ใน prefab) |
| เควสเนื้อเรื่อง | `QuestSO` + เป้าหมาย → ใส่ในรายการ `Quests` ของ QuestLog → ใส่ใน `storyQuests` ของ NPC (หรือตั้ง Start Item / Start Event) |
| เป้าหมายเควสแบบใหม่ | subclass ของ `QuestObjectiveSO` แล้ว override `On...` ของข่าวที่สนใจ (ถ้าต้องใช้ข่าวใหม่ ให้เพิ่ม struct ข่าวในกล่องของผู้ส่ง) |
| เควสเสิร์ฟอาหาร | `ServeDishObjectiveSO` (วัตถุดิบหลัก + Dish Count + ผู้รับ) ใส่ใน `QuestSO` ผู้รับต้องมี `NPCHandover` |
| NPC ที่รับของได้ | ใส่ `NPCHandover` ตั้ง Give Label กับ Default Thanks (`HandoverBox` ถูกใส่ให้เอง ปรับขนาดกล่องได้ที่นั่น) |
| ภาชนะเสิร์ฟใหม่ (ชาม ถาด) | prefab ที่มี `Item` + `EquippableItem` (Contents = Freeze) + `ServingFoodContainer` + ลูกที่มี trigger collider |
| ที่เก็บที่รับของจากมือ | `IStorageRules` ที่ `AcceptsHeldItems = true` |
| สถานีใหม่ | subclass หรือใช้ `Station` ตรงๆ ของที่เปิด/ปิดตามการเข้าออกทำเป็น `IStationModule` แล้ววางเป็นลูกของสถานี |
| ปุ่มใหม่ | ใส่ใน action map ของสถานการณ์ที่ใช้ แล้วอ้างผ่าน `InputActionReference` |
| ระบบที่ต้อง save | `ISaveSection` + `SaveService.Instance.Register(this)` ใน Start |
| cutscene ใหม่ | `CutsceneSO` (รหัสไม่ซ้ำ + Trigger + Trigger Id) → ใส่ในรายการ `Cutscenes` ของ CutsceneScheduler → ในฉากวาง `CutsceneStage` + Timeline (ดู `docs/CUTSCENE_GUIDE.md`) |
| ความสามารถใหม่ของ NPC | subclass ของ `NPCCapability` เติมตัวเลือกใน `BuildOptions` แล้วใส่บน NPC ที่ต้องการ |
| มาตรวัดใหม่ของ AI | `NeedSO` / `WantSO` / `FeelingSO` ใน `GameData/AI/Meters/` → ใส่ใน `AgentVitals` ของตัวละคร |
| เป้าหมายใหม่ของ AI | `AIGoalSO` (ชั้น + Considerations + มาตรวัดเป้าหมาย + สภาพที่ต้องการ) → ใส่ใน `Goals` ของ `AIProfileSO` |
| การกระทำใหม่ของ AI | subclass ของ `AIActionSO` (`CanRun` + `Begin` ที่คืน `ActionRun`) พร้อมเงื่อนไขและผลเป็น `FactSO` → สร้าง asset → ใส่ใน `Actions` ของ `AIProfileSO` |
| ของที่ AI ใช้ได้ | ใส่ `SmartObject` ที่วัตถุในฉาก ตั้งจุดยืนใช้ เวลาใช้ และมาตรวัดที่ช่วย (ถ้าผู้เล่นใช้ของนี้ได้ด้วย ให้ implement `IOccupancy` บนวัตถุเดียวกัน) |

## 6. เครื่องมือตอนพัฒนา

- **Backspace**: เปิดหรือปิด save (จำค่าข้ามการกด Play)
- `GameData/Dev/DevSettings` → **Dev Locations Enabled**: เปิดหรือปิดประตูไปพื้นที่ทดสอบ
- `GameData/Dev/DevSettings` → **Skip Cutscenes**: ข้ามทุก cutscene ทันที (ผลตอนจบยังถูกใส่ครบ)
- `DynamicFontSaveCleaner`: ล้างตัวอักษรที่ฟอนต์ TMP แบบ Dynamic สร้างระหว่างใช้งานก่อนบันทึก ไฟล์ฟอนต์จึงไม่เปลี่ยนใน git
- test: Window → General → Test Runner → EditMode (ครอบคลุม grid, กฎที่เก็บ, สถานะไอเทม, เควส, save, รูปแบบไฟล์ save, การซ้อนโหมด, การทำอาหาร, คิว cutscene และทุกชั้นของ AI) รันเฉพาะ assembly `ProjectCook.Tests.EditMode` เพื่อข้ามเทสตัวอย่างของ package
- **Window → Project Cook → Agent Debug**: ดูและทดสอบ AI ของตัวละคร (ดูหัวข้อ AI ของตัวละคร)
- **Project Cook → Validate Project** (`Editor/ProjectValidator`): ตรวจรหัสว่างหรือซ้ำ (ไอเทม เควส NPC cutscene meter), รหัสที่อ้างถึงแต่ไม่มีใครส่ง (เหตุการณ์ NPC เควส จุดเกิดของประตู), ไอเทมที่ไม่มี prefab, ป้ายที่ไม่มีใครใช้, component ที่ script หาย, สถานีที่ไม่มีกล้องหรือไม่มีทางกด F เข้า และจุดวางที่ไม่ตั้งป้าย ผลขึ้นใน Console คลิกแล้วไปที่ต้นเหตุ ไม่แก้อะไรเอง จุดวางกับสถานีตรวจเฉพาะฉากที่เปิดอยู่ รันก่อน commit ทุกครั้งที่แก้ข้อมูลเกม
- **ไฟล์ `.asset` แบบ binary** (เช่น TerrainData ซึ่งเป็น binary แม้ตั้ง Force Text) ต้องอยู่ในรายการ `binary` ของ `.gitattributes` ไม่งั้น git แปลงตัวขึ้นบรรทัดใหม่จนไฟล์พัง ตอนนี้มี `LightingData.asset` กับ `*Terrain*.asset` ไฟล์ binary ชื่ออื่นต้องเพิ่มเอง

## 7. ที่ยังไม่ทำ (ตั้งใจเลื่อนไว้)

- ของซ้อนในของ (กล่องในกระเป๋า) และเก็บจานเข้ากระเป๋า (ข้อมูลรองรับแล้ว เหลือใส่ `StorableItem` ให้ภาชนะ)
- เควสส่งของทั่วไปแบบ Tarkov (จับคู่ของกับหลายเควสพร้อมกัน), ของขวัญเพิ่มความสนิท, เควสหลายจานที่ทยอยส่ง, กฎห้ามมีเควสอาหารรอผู้รับคนเดียวกันสองเรื่อง
- สถานะของเครื่องในบ้าน (ระดับไฟลูกบิด, ตำแหน่งกระทะ, เพลงที่เล่น) ยังไม่ถูก save
- ระบบตายแล้วเสียของ / หนีออก, ช่องอุปกรณ์และชุด build, อาวุธ, ตัวสร้างแมพจากห้อง, บทสนทนาแตกเส้นเรื่อง

## แหล่งอ้างอิงของแนวทาง

- Unity Open Project "Chop Chop": [Game architecture overview](https://github.com/UnityTechnologies/open-project-1/wiki/Game-architecture-overview) (โครงฉากแบบ persistent + พื้นที่, InputReader สลับชุดปุ่มตามบริบท, save เป็นก้อนเดียวอ้างด้วยรหัส)
- Unity Boss Room: [Architecture](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.4/manual/samples/bossroom/architecture.html) (แยก assembly ตามระบบของเกม, pub/sub แบบมีชนิด)
- Unreal Subsystems และ Lyra (ระบุอายุของ service ให้ชัด, ส่งข้อความระหว่างระบบ)
- Zero Sievert (save เฉพาะในฐาน), Escape from Tarkov ("Found in raid", ส่งของเควสผ่านหน้าต่างให้ผู้เล่นเลือกเอง)
- ภาชนะเป็นเจ้าของอาหาร: Unity [OnTriggerExit](https://docs.unity3d.com/ScriptReference/Collider.OnTriggerExit.html) ไม่ถูกเรียกเมื่อวัตถุใน trigger ถูกปิดหรือลบ บัญชีจากเหตุการณ์ trigger อย่างเดียวจึงเชื่อไม่ได้, Stardew Valley [Quests](https://stardewvalleywiki.com/Quests) (เควสส่งของต้องยื่นของให้เอง)
- Robert Nystrom, [Game Programming Patterns: Singleton](https://gameprogrammingpatterns.com/singleton.html)
- Cutscene: Chop Chop [Scripts/Cutscenes](https://github.com/UnityTechnologies/open-project-1/tree/main/UOP1_Project/Assets/Scripts/Cutscenes) (ผูก Timeline ตอนเล่น, ค้างไทม์ไลน์ด้วยความเร็ว 0), Pixel Crushers [Cutscene Sequences](https://www.pixelcrushers.com/dialogue_system/manual2x/html/cutscene_sequences.html) (คำสั่ง `required` = ผลที่ต้องเกิดแม้กดข้าม), [Cinemachine 3.1 + Timeline](https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1/manual/concept-timeline.html), Witcher 3 GDC 2016 (cutscene ทำมือเฉพาะจุดสำคัญ ที่เหลือเป็นบทสนทนาแบบระบบ)
