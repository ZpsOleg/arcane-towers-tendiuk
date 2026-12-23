# Progress

- [x] Новий Unity 6 Universal 2D проєкт створено.
- [x] Оригінальний DOCX додано в корінь.
- [x] Документацію додано.
- [x] Стиль [ВІЗУАЛ] обрано.
- [x] MainMenu та BattleArena створено.
- [x] Арена, дороги, waypoint-и й зони появи створені.
- [x] Споруди та HP працюють.
- [x] Чотири типи військ працюють.
- [x] Автоматичний рух і бій працюють.
- [x] Енергія та цикл колоди працюють.
- [x] Fireball і Heal працюють.
- [x] AI грає карти.
- [x] Повний матч, таймер і результати працюють.
- [x] Restart і Main Menu працюють.
- [x] Графіка, анімації, VFX, музика й SFX завершені.
- [x] QA пройдено.
- [ ] Build створено й запущено.

## Журнал
Після кожного етапу додавати дату, зміни, фактичні тести, PASS/FAIL/NOT TESTED та відомі проблеми.

### 2026-12-19 — Етап 1: Аудит і планування (Bootstrap) — оновлено після додавання DOCX
- **Зміни:** Проведено повний аудит Unity-проєкту (`6000.6.7f1`, URP 2D), структури `Assets`, пакетів, налаштувань вводу (`activeInputHandler: 1` — New Input System), Build Settings та наявності `Unity.exe`. Повністю прочитано `Arcane_Towers_Unity_assignment.docx` і звірено з `PROJECT_MASTER.md`, `GAME_DESIGN.md`, `TECHNICAL_ARCHITECTURE.md`, `VISUAL_AUDIO.md`, `DEVELOPMENT_PLAN.md`. Підготовлено 3 концепції `[ВІЗУАЛ]`, архітектуру та порядок реалізації MVP.
- **Фактичні тести:** Перевірка файлів проєкту, `ProjectVersion.txt`, `manifest.json`, `EditorBuildSettings.asset`, `ProjectSettings.asset`, наявності `Unity.exe`, повне вичитування DOCX. Play Mode тести ще не запускались (`NOT TESTED`).
- **Відомі проблеми / блокери:**
  - Візуальний стиль `[ВІЗУАЛ]` очікує вибору користувача.
  - Очікується підтвердження архітектури та плану перед початком створення сцен і систем.

### 2026-12-19 — Етапи 2 і 3: Сцени, арена, споруди та оборона
- **Зміни:**
  - Затверджено стиль «Годинниковий Ефір» (Arcane Steampunk / Brass & Aether 2D), оновлено `VISUAL_AUDIO.md` та `ASSET_CREDITS.md`.
  - Створено єдиний набір 2D-спрайтів (`Assets/Art/Sprites/Steampunk/`) і матеріал `SteampunkSpriteUnlit.mat`.
  - Створено C#-скрипти: `GameTypes`, `Health`, `TargetingUtility`, `LaneWaypoints`, `Projectile`, `Building`, `BuildingCombat`, `WorldHealthBar`, `MainMenuUI`, `BattleHUDController`, а також Editor-інструмент `Stage2And3Builder` + `SteampunkArtGenerator`.
  - У Unity Editor створено префаби `AetherBolt.prefab`, `MainFortress.prefab`, `DefenseTower.prefab` та сцени `MainMenu.unity` і `BattleArena.unity` (додані в `EditorBuildSettings`).
  - Налаштовано 6 споруд (`3000 / 1500 / 1500 HP`), 2 дороги з waypoint-ами, 2 зони спавну на сторону, камеру, Canvas, EventSystem (`InputSystemUIInputModule`).
- **Фактичні тести:**
  - Unity PlayMode Test Runner (`Stage2And3PlayModeTests`): **4/4 PASS** (`MainMenu_StartBattle_LoadsBattleArena`, `BattleArena_HasSixBuildings_CorrectHP_AndNoMissingScripts`, `DefenseTower_AttacksAndDestroysEnemyGroundAndAir_NeverAttacksAllies`, `Building_WhenDestroyed_BecomesRuinedAndUnregisters`).
  - Під час першого прогону PlayMode-тестів виявлено й виправлено надто великий радіус башти (`4.2` → `3.2`), через який ворожа башта могла діставати через центр до зони спавну гравця.
  - Знято та візуально перевірено 1920x1080 скриншоти обох сцен у Unity; виявлено й виправлено затемнення URP 2D (`Sprite-Unlit-Default`) та Z-позицію камери в `MainMenu`.
- **Відомі дрібні зауваження:**
  - Переведено проєкт у класичний портретний формат `9:16` (`PlayerSettings: 540x960 Windowed`, `CanvasScaler: 1080x1920`), розширено висоту арени (`Y ∈ [-7.4, +7.4]`), HP-бар `AI_MainFortress` тепер повністю всередині арени, PlayMode-тести повторно пройдено (**4/4 PASS**).

### 2026-12-19 — Етапи 4 і 5: Війська, рух, бій, енергія та циклічна колода
- **Зміни:**
  - Створено ScriptableObjects (`UnitData`, `SpellData`, `CardData`, `DeckConfig`) та 13 `.asset`-файлів у `Assets/ScriptableObjects/` (4 юніти, 2 заклинання, 6 карт, `DefaultDeck`).
  - Створено 4 префаби юнітів (`Warrior`, `Archer`, `Golem`, `Drone`) у стилі «Годинниковий Ефір» із чіткими силуетами, командними кільцями, тінями (для Дрона зміщена вниз) та світовими HP-барами.
  - Реалізовано `Unit`, `UnitMovement` (waypoint-рух обома дорогами без повернення назад), `UnitCombat` (пошук допустимих цілей із урахуванням `Ground/Air/Building` та `BodyRadius` споруд), `EnergySystem` (окремо `PlayerEnergy` та `AIEnergy`: 5/10, `+0.5/с` → `+1/с` після 180с), `CardDeck` (окремо `PlayerDeck` та `AIDeck`: 6 карт, 4 у руці, 2 у черзі) та інтерактивні `CardView` у `BattleHUDCanvas`.
  - Виправлено `MissingReferenceException` у `Projectile.cs` та `TargetingUtility.cs` при знищенні юніта-цілі під час польоту снаряда.
- **Фактичні тести:**
  - Unity PlayMode Test Runner (`Stage2And3PlayModeTests` + `Stage4And5PlayModeTests`): **9/9 PASS** (`0` помилок). Перевірено: Воїн ігнорує Дрона; Лучник знищує Дрона; Голем ігнорує війська й іде на будівлі; регенерація енергії, межа 180 с, максимум 10, блокування без енергії; цикл колоди 6→4+2 для гравця та AI.
- **Відомі зауваження:**
  - Розміщення юнітів кліком по арені та виконання заклинань `Fireball`/`Heal` будуть підключені на Етапі 6.

### 2026-12-19 — Етапи 6 і 7: Заклинання, керування гравця, AI та повний цикл матчу (MVP досягнуто)
- **Зміни:**
  - Реалізовано `SpellCaster`, `SpellEffectVisual` (префаб `SpellAreaVFX.prefab` із точним збігом візуального діаметра `2 * radius`), `UnitSpawner`, `PlayerInputController` (New Input System: підсвітка двох зон спавну гравця, preview радіуса заклинання по всій арені, скасування ПКМ/`Esc`, текстовий фідбек без витрати енергії при невалідній точці).
  - Реалізовано `AIController` (окремі `AIEnergy` і `AIDeck`, періодичний вибір доступної карти, лівої/правої дороги, розумний вибір цілі для `Fireball` і `Heal`).
  - Реалізовано `MatchManager` (таймер 240с, прискорення `x2` енергії в останню хвилину, миттєва перемога/поразка за фортецею, тайбрейки: знищені башти → сумарний HP споруд → `Draw`, чистий `Restart` і повернення в `MainMenu`) та `ResultPanel` UI.
  - Підключено всі посилання в `BattleArena.unity` через `Stage6And7Builder`.
- **Фактичні тести:**
  - Unity PlayMode Test Runner (`Stage2And3PlayModeTests` + `Stage4And5PlayModeTests` + `Stage6And7PlayModeTests`): **13/13 PASS** (`0` помилок). Перевірено валідне/невалідне розміщення, `Fireball` (лише вороги в радіусі), `Heal` (лише союзники в радіусі), автономні дії AI з власною енергією, миттєву перемогу за фортецею, тайбрейки, `Draw` та повний `Restart`.
- **Поточний стан:** Повний робочий MVP-матч готовий. Наступний крок — Етап 8 (аудіо: музика, SFX, VFX влучань/виклику/руйнування та візуальне полірування).

### 2026-12-20 — Етап 8: Виправлення якості рендера, фінальна 2D-графіка, анімації, VFX та аудіо
- **Зміни:**
  - **Якість рендера:** увімкнено `MSAA 4x` в `UniversalRP.asset`, збільшено дефолтне портретне вікно до `720x1280` (`resizableWindow = true`), увімкнено `Mipmaps + Trilinear + Aniso 4` для всіх світових спрайтів.
  - **2D-арт («Годинниковий Ефір»):** оновлено `SteampunkArtGenerator.cs` до високої роздільності (`512x512` / `384x384` / `256x256`) з SDF-згладжуванням країв, направленим металічним/кам'яним освітленням, фактурою бруківки й міді, заклепками, окремими шестернями, роторами Дрона та тріщинами пошкоджень (`DamageCracks.png`). Додано `Outline` на UI-тексти.
  - **Анімації:** `AmbientVisualAnimator` (безперервне обертання шестерень фортець/башт, швидке обертання подвійних пропелерів Дрона, пульсація реакторів), поворот юнітів за напрямком руху/атаки, ривок у ближньому бою та віддача у дальньому, візуальний стан пошкодження споруд при `HP <= 55%`.
  - **VFX:** створено 4 `ParticleSystem`-префаби (`SpawnVFX`, `HitVFX`, `DestroyVFX`, `HealBurstVFX`) із самоочищенням, `VFXManager` із легким `CameraShake` на `Fireball` і руйнування башти.
  - **Аудіо:** синтезовано безшовний луп фонової музики (`ClockworkAether_Theme.wav`, з прискоренням `1.07x` в останню хвилину) та 12 SFX (`SFX_*.wav`), підключено `AudioManager` (з антиспам-кулдауном і кнопкою `ЗВУК` у HUD) в `MainMenu` та `BattleArena`. Оновлено `ASSET_CREDITS.md`.
- **Фактичні тести:**
  - Unity PlayMode Test Runner (`Stage2And3` + `Stage4And5` + `Stage6And7` + `Stage8PlayModeTests`): **15/15 PASS** (`0` помилок). Перевірено музику, rate-limited SFX, перемикання Mute, спавн і автоочищення всіх 4 VFX-префабів, появу тріщин пошкоджень при `HP <= 55%`.
  - Під час першого прогону тестів виявлено й виправлено скидання посилань VFX-префабів у `Stage8PolishBuilder` через `OpenScene` до призначення — перенесено завантаження префабів усередину `PolishBattleArenaScene`, усі 4 GUID підтверджено в `BattleArena.unity`.

### 2026-12-20 — Етап 8 (Оновлення Full HD 1920x1080 Illustrated Edition)
- **Зміни:**
  - Переведено проєкт на нативну роздільність **Full HD `1920x1080` (16:9)** з компоновкою: зліва ~70% вертикальна 2.5D арена, справа ~30% орнаментальна стімпанк-панель HUD (`SideHUDPanel`).
  - Згенеровано та імпортовано 13 високодеталізованих ілюстрацій у стилі «Годинниковий Ефір» (`Assets/Art/Illustrated/`): `MainMenu_KeyArt`, `BattleArena_Map`, `SidePanel_BG`, 6 портретів карт, 4 chroma-key 2.5D споруди (`Fortress_Player/AI`, `Tower_Player/AI`) та 4 ілюстровані латунні медальйони юнітів (`UnitToken_*`).
  - Оновлено UI/UX: 10-сегментна шкала енергії, 2×2 великі портретні карти з гарячими клавішами `1–4`, прев'ю `ДАЛІ` (2 наступні карти черги), числові HP-бари (`3000` / `1500`) із латунними виносками біля споруд, головне меню з Key Art, вікном `Як грати` та окремими перемикачами `Музика` / `Звуки`.
  - Оновлено `ASSET_CREDITS.md`.
- **Фактичні тести:**
  - Unity PlayMode Test Runner (`Stage2And3` + `Stage4And5` + `Stage6And7` + `Stage8PlayModeTests`): **15/15 PASS** (`0` помилок, звіт `Logs/fullhd_playmode_results.xml`).
  - Знято та візуально перевірено Full HD `1920x1080` (`MSAA 4x`) скриншоти обох сцен.

### 2026-12-20 — Етап 8 (Оновлення V2: оригінальна компоновка, повнотілі анімації юнітів і частинки)
- **Зміни:**
  - **Оригінальний вигляд `MainMenu` та `BattleArena`:** перекомпоновано `MainMenu` (верхній герб + нижня горизонтальна латунна консоль керування + дзеркальний теплий Key Art + частинки іскор, відмінний від референсу) та `BattleArena` (**оригінальна 3-колонкова консоль**: ліва панель телеметрії/таймера/черги `ДАЛІ` | центральна тепла бронзово-стімпанк арена з 3 обертовими шестернями в розломі | права панель колоди й 10-сегментної енергії).
  - **Повнотілі покадрові анімації юнітів (без «кружечків»):** створено `UnitSpriteAnimator` та 28 кадрів (`Assets/Art/AnimatedUnits/`: по **4 кадри ходьби + 3 кадри атаки** для Воїна, Лучника, Голема та Дрона), плоский командний індикатор під ногами.
  - **Частинки карти, вибухів і заклинань:** додано 14 ambient `ParticleSystem` на арені (туман та іскри в розломі, 4 багряні жаровні, 4 ефірні ліхтарі, 4 парові труби), дим пошкоджених споруд (`DamagedSmoke`), світлові сліди (`TrailRenderer`) на снарядах і багатошарові вибухи (`Fireball`/`DestroyVFX`: спалах + вогняне ядро + 36 іскор + 22 хмари диму; `HealBurstVFX`: 24 хрести + 30 іскор; `SpawnVFX`: ефірні іскри + пара).
- **Фактичні тести:**
  - Unity PlayMode Test Runner: **16/16 PASS** (`0` помилок, включно з новим тестом `UnitsHaveFullBodyWalkAndAttackAnimations_AndArenaHasAmbientParticles`, звіт `Logs/v2_playmode_results.xml`).
  - Візуально перевірено оновлені `1920x1080` скриншоти (`v2_main_menu.png`, `v2_battle_arena.png`).

### 2026-12-20 — Етап 8 (Оновлення V3: AI-згенеровані 2×2 спрайт-листи всіх 4 юнітів)
- **Зміни:**
  - Згенеровано 4 ілюстровані 2×2 спрайт-листи у стилі «Годинниковий Ефір» (по **2 кадри ходьби + 2 кадри атаки** для кожного з 4 юнітів: Воїн, Лучник, Голем, Дрон).
  - Через `AIUnitSpriteSheetImporter.cs` нарізано всі 16 кадрів із chroma-key очищенням, вирівнюванням базової лінії ніг (`Assets/Art/AnimatedUnits/`), створено темні овальні тактичні підставки (`UnitBaseOval.png`) із кобальтово-синім/багряним обідком та підключено в `UnitSpriteAnimator` на всіх 4 префабах юнітів.
  - Оновлено `ASSET_CREDITS.md`.
- **Фактичні тести:**
  - Unity PlayMode Test Runner: **16/16 PASS** (`0` помилок, звіт `Logs/v3_playmode_results.xml`).
  - Візуально перевірено Full HD `1920x1080` скриншот (`v3_ai_units_battle_arena.png`) з усіма 4 юнітами обох команд у позах руху й атаки.

### 2026-12-20 — Етап 9: Повне QA-тестування, виправлення багів, покращений тактичний AI та баланс
- **Знайдені та виправлені баги / покращення:**
  1. **Симетрія дальності споруд (`BuildingCombat.cs`):** вимірювання дистанції до цілей переведено з `firePoint.position` (`Y + 0.76`) на симетричний центр `building.Position` (`±3.25` / `±4.85`), при цьому постріл снаряда й далі виходить із верхньої точки башти `firePoint.position`. Усунуто асиметрію дальності `0.76` між вежами гравця та AI.
  2. **Баланс-фікс експлойту Лучника (`Unit_Archer.asset`):** зменшено `attackRange` Лучника з `3.1` → `2.7` (не змінюючи задані HP споруд, вартість карт та правила енергії). Тепер ефективна дальність Лучника по вежі `2.7 + 0.58 = 3.28 < 3.45` — Лучник більше не може безкарно знищувати Оборонну вежу поза її радіусом вогню, водночас зберігаючи перевагу по дальності над Дроном (`2.3`).
  3. **Покращений тактичний AI (`AIController.cs`):** замість випадкового вибору впроваджено оцінку поля бою за чесними правилами (`AIEnergy` + `AIDeck`): захист атакованої дороги, пріоритет антиповітряних юнітів/Fireball проти повітряного Дрона, прицілювання Fireball у скупчення ворогів або добивання слабкої вежі, Heal по поранених союзниках, атака слабшої дороги гравця та періодичне накопичення ефіру на Голема.
  4. **Збереження стану звуку та чистота переходів (`AudioManager.cs`, `BattleHUDController.cs`, `MatchManager.cs`):** налаштування `Музика`/`Звуки`/`ЗВУК` тепер зберігаються між переходами `MainMenu ↔ BattleArena ↔ Restart`, кнопка HUD синхронізується в `OnEnable`/`Start`, а при виході в меню або рестарті гарантовано очищується `TargetingUtility` і скидається прискорений `pitch` музики (`1.0x`).
  5. **М'яке розведення союзників (`UnitMovement.cs`):** додано делікатне розведення союзних юнітів одного домену (`minSpacing = 0.44`), щоб війська на одній дорозі не зливалися в одну точку.
  6. **Очищення попереджень Unity 6.6:** замінено застарілі `FindObjectsByType(..., FindObjectsSortMode.None)` та `FindFirstObjectByType` на актуальні перевантаження Unity 6 — компіляція тепер дає **0 помилок і 0 попереджень** (`LOG_ISSUES_COUNT: 0`).
- **Фактичні тести (Unity PlayMode Test Runner — `Logs/stage9_qa_results.xml`, `Logs/stage9_qa.log`):**
  - Загалом: **23/23 PASS**, `0` FAIL, `0` SKIPPED, `0` compiler errors/warnings, `0` `NullReferenceException`/`MissingReferenceException`.
  - Додано 7 нових QA/баланс-тестів у `Stage9QABalanceTests.cs` (`MainMenu_NoMissingScripts_HowToPlay_AndAudioMutePersistsToBattle`, `Towers_HaveSymmetricRange_AndArcherCannotOutrangeDefenseTower`, `BothLanes_UnitsAdvanceAcrossBridge_AndAlliesSoftSeparate`, `TacticalAI_DefendsThreatenedLane_AndTargetsFireballAtClusters`, `MatchManager_AllEndConditions_PlayerFortressDefeat_TimeoutBranches_AndDoubleEnergy`, `SpellRules_FireballAnywhereAndHealNeverHealsBuildings`, `LiveCombatSoakTest_ActiveMatchRunsCleanlyWithZeroExceptions`).
- **Відомі зауваження:**
  - Кнопку фізичного виходу `ВИЙТИ` (`Application.Quit`) перевірено кодом (у Unity Editor зупиняє Play Mode), повноцінний вихід із `.exe` буде перевірено на Етапі 10 після збірки Windows Build.
- **Додаткові правки балансу та руху (за запитом користувача):**
  - Зменшено розміри спрайтів і хітбоксів усіх 4 юнітів (~18%: `Warrior`, `Archer`, `Golem`, `Drone` — префаби + `bodyRadius`/`visualScale`), швидкість пересування (~20%: `1.22 / 1.15 / 0.78 / 1.68`) та дальність атаки (`0.62 / 2.3 / 0.78 / 1.9`).
  - Виправлено перетин центральної «річки»/розлому в `UnitMovement.cs`: наземні війська тепер маршрутизуються через найближчий міст (`X = ±3.12`) і фізично не можуть зайти в непрохідну зону розлому поза мостами (літаючий Дрон вільно летить над розломом).
  - Мінімізовано зміщення при атаці в `Unit.cs` (`lungeDist: 0.015 / -0.008`, `scalePulse: 2%`) — Воїн, Голем і Лучник залишаються практично на місці під час анімації атаки.
  - Зменшено радіуси заклинань на 50%: `Fireball` (`2.1 → 1.05`) і `Heal` (`2.3 → 1.15`).
  - Повторний прогін PlayMode-тестів (`Logs/stage9_polish_results.xml`, включно з новим тестом `GroundUnits_NeverCrossRiverOutsideBridges_AndSpellsHaveHalvedRadius`): **24/24 PASS**, **0 помилок і попереджень**.
- **Фінальне полірування аудіо, назв і Вогняної кулі (2026-12-21):**
  - Створено дві окремі 32-секундні стерео-композиції зі стерео-реверберацією (`SteampunkAudioGenerator.cs`): оркестрову увертюру для меню (`ClockworkAether_Menu.wav`) та динамічний стімпанк-марш для бою (`ClockworkAether_Battle.wav`), оновлено оркестрові фанфари `SFX_Victory`/`SFX_Defeat`/`SFX_Draw` і додано `SFX_FireballCharge.wav`.
  - У `AudioManager.cs` + `MatchManager.cs` додано зупинку бойової музики при настанні Перемоги/Поразки/Нічиєї (`StopBackgroundMusic()`) до повернення в меню або рестарту.
  - Переназвано всіх 4 юнітів у стімпанк-стилі (в `Unit_*.asset`, `Card_*.asset`, `HowToPlayPanel`, із `BestFit` на картках): **Паровий Лицар**, **Ефірний Стрілець**, **Паровий Колос**, **Автоматон-Дрон**.
  - Перероблено Вогняну кулю (`DelayedSpellZone.cs`, `FireballGearZone.png`, `FireballGearZone.prefab`, `Spell_Fireball.asset: castDelay = 1.5`): при застосуванні спочатку з'являється обертова латунна шестерня з внутрішнім індикатором заряду й іскрами, яка через `1.5 с` детонує.
  - Повторний прогін усіх PlayMode-тестів (`Logs/stage9_final_polish_results.xml`): **24/24 PASS**, **0 помилок і попереджень**.
- **Оновлення «Паровий двигун», «Тесла імпульс» і музики бою (2026-12-22):**
  - У `SteampunkAudioGenerator.cs` виправлено формулу вібрато на обмежену фазову модуляцію (без наростання спотворень у часі), прибрано лідовий інструмент **лише** у бойовій темі (`ClockworkAether_Battle.wav`), залишивши ліди в меню (`ClockworkAether_Menu.wav`) та фанфарах перемоги/поразки. Додано SFX `SFX_TeslaCharge.wav` і `SFX_TeslaPulse.wav`.
  - Перейменовано й перероблено Вогняну кулю → **«Паровий двигун»** (`Spell_Fireball.asset` / `Card_Fireball.asset`): радіус збільшено на 20% (`1.05 → 1.26`), оновлено ілюстрацію картки (`CardArt_SteamEngine.png`), нейтрально-сріблястий спрайт шестерні (`FireballGearZone.png`) тепер плавно прогрівається протягом `1.5 с`: **світло-сірий → оранжевий → червоний** перед вибухом (`DelayedSpellZone.cs`).
  - Додано нове заклинання **«Тесла імпульс»** (`Spell_TeslaPulse.asset`, `Card_TeslaPulse.asset`, ілюстрація `CardArt_TeslaPulse.png`, вартість `4`, додано в `DefaultDeck.asset` — тепер 7 карт: 4 у руці + 3 у черзі): радіус `1.134` (`-10%` від «Парового двигуна»), бірюзовий заряд `1.0 с`, після детонації наносить `20%` від `MaxHealth` ворожим юнітам і паралізує (стан `2.0 с`: зупинка руху й атак у `Unit`/`UnitCombat`) ворожих юнітів, а ворожим баштам наносить `0` шкоди та зупиняє їх атаки на `2.0 с` (`Building`/`BuildingCombat`). Навчено `AIController` використовувати «Тесла імпульс».
  - Повторний прогін усіх PlayMode-тестів (`Logs/steam_tesla_playmode_results.xml`, включно з новим тестом `TeslaPulse_DelaysOneSecond_Deals20PercentMaxHpAndStunsUnitsAndTowersForTwoSeconds`): **25/25 PASS**, **0 помилок і попереджень**.
