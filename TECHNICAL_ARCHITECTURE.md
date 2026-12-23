# Technical Architecture

## Unity
Unity 6, Universal 2D / URP 2D. C#. Сцени та всі об'єкти мають залишатися редагованими в Unity Editor.

## Структура Assets
- Scenes: MainMenu, BattleArena
- Scripts/Core: GameManager, MatchManager
- Scripts/Systems: EnergySystem, CardDeck, AIController, Targeting
- Scripts/Gameplay: Unit, UnitMovement, UnitCombat, Building, BuildingCombat, Spell
- Scripts/UI: MainMenuUI, BattleUI, CardView, ResultPanel
- Scripts/Audio: AudioManager
- ScriptableObjects/Cards, ScriptableObjects/Units
- Prefabs/Units, Buildings, Projectiles, UI, VFX
- Art, Audio/Music, Audio/SFX

## Відповідальність
- MatchManager: стан матчу, таймер 240 секунд, умови завершення.
- EnergySystem: Max 10, Initial 5, +0.5/sec перші 180 секунд, +1/sec останню хвилину.
- CardData: назва, опис, тип, ціна, іконка, посилання на UnitData або SpellData.
- CardDeck: шість карт, чотири доступні, використана карта йде в кінець черги.
- UnitData: prefab, HP, швидкість, шкода, attack/detection range, cooldown, тип юніта й допустимі цілі.
- Unit/Health: HP, отримання шкоди, смерть, події зміни HP.
- UnitMovement: waypoint-рух з урахуванням команди й дороги.
- UnitCombat/Targeting: пошук допустимих ворожих цілей, рух, атака, повторний пошук.
- Building/BuildingCombat: HP і автоматична оборона від наземних та повітряних ворогів.
- Spell: Fireball area damage, Heal area heal.
- AIController: окрема енергія/колода, вибір карти та дороги.
- BattleUI: timer, energy, cards, HP, placement feedback, result, restart.
- AudioManager: музика та SFX.

## Важливе
Не створювати монолітний GameManager. Важливі параметри мають бути видимі в Inspector. Не залишати Missing Script, Missing Prefab, compile errors, NullReferenceException. Сцени мають бути в Build Settings.
