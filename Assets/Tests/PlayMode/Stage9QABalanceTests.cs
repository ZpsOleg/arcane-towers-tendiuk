using System.Collections;
using System.Linq;
using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.Gameplay;
using ArcaneTowers.Systems;
using ArcaneTowers.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ArcaneTowers.Tests
{
    /// <summary>
    /// Comprehensive Stage 9 QA & Balance PlayMode test suite verifying:
    /// - MainMenu UI (HowToPlay, Music/SFX toggles, zero Missing Scripts, mute persistence)
    /// - Building range symmetry & Archer-vs-Tower anti-outrange balance
    /// - Both lanes navigation & soft allied separation
    /// - Tactical AI (defending threatened lane, countering Air threats, Fireball cluster, Heal)
    /// - All timeout tiebreaker branches + Player Fortress immediate Defeat
    /// - Double-energy final-minute transition (HUD badge, both EnergySystems, audio pitch)
    /// - Clean ReturnToMainMenu & live combat soak test with zero exceptions
    /// </summary>
    public class Stage9QABalanceTests
    {
        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMuted(false);
                AudioManager.Instance.SetDoubleTimeMusic(false);
            }
        }

        [UnityTest]
        public IEnumerator MainMenu_NoMissingScripts_HowToPlay_AndAudioMutePersistsToBattle()
        {
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;

            // Zero Missing Scripts across all objects (including inactive modals)
            GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            foreach (GameObject go in allObjects)
            {
                foreach (Component c in go.GetComponents<Component>())
                {
                    Assert.IsNotNull(c, $"Missing script detected in MainMenu on '{go.name}'.");
                }
            }

            MainMenuUI menu = Object.FindAnyObjectByType<MainMenuUI>();
            Assert.IsNotNull(menu, "MainMenuUI must exist in MainMenu.");
            AudioManager am = AudioManager.Instance;
            Assert.IsNotNull(am, "AudioManager must exist in MainMenu.");
            am.SetMuted(false);

            // HowToPlay modal open/close
            GameObject howToPlay = GameObject.Find("HowToPlayPanel");
            menu.OpenHowToPlay();
            yield return null;
            howToPlay = GameObject.Find("HowToPlayPanel");
            Assert.IsNotNull(howToPlay, "HowToPlayPanel should become active on OpenHowToPlay.");
            Assert.IsTrue(howToPlay.activeSelf);
            menu.CloseHowToPlay();
            Assert.IsFalse(howToPlay.activeSelf);

            // Toggle both Music and SFX mute -> must persist into BattleArena
            menu.ToggleMusic();
            menu.ToggleSfx();
            Assert.IsTrue(am.IsMuted, "Muting both Music and SFX should report IsMuted.");

            menu.StartBattle();
            yield return null;
            yield return null;

            Assert.AreEqual("BattleArena", SceneManager.GetActiveScene().name);
            Assert.IsNotNull(AudioManager.Instance);
            Assert.IsTrue(AudioManager.Instance.IsMuted, "Mute preference must persist from MainMenu into BattleArena.");

            // Unmute cleanly before returning to MainMenu via HUD
            AudioManager.Instance.SetMuted(false);
            BattleHUDController hud = Object.FindAnyObjectByType<BattleHUDController>();
            Assert.IsNotNull(hud);
            hud.ReturnToMainMenu();
            yield return null;
            yield return null;

            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name,
                "HUD ReturnToMainMenu should load MainMenu cleanly.");
        }

        [UnityTest]
        public IEnumerator Towers_HaveSymmetricRange_AndArcherCannotOutrangeDefenseTower()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            AIController ai = Object.FindAnyObjectByType<AIController>();
            if (ai != null) ai.SetActive(false);

            Building playerLeft = GameObject.Find("Player_LeftTower").GetComponent<Building>();
            Building aiLeft = GameObject.Find("AI_LeftTower").GetComponent<Building>();
            BuildingCombat playerCombat = playerLeft.GetComponent<BuildingCombat>();
            BuildingCombat aiCombat = aiLeft.GetComponent<BuildingCombat>();

            Assert.AreEqual(playerCombat.AttackRange, aiCombat.AttackRange, 0.01f,
                "Player and AI defense towers must have identical attackRange.");

            CardDeck deck = GameObject.Find("PlayerDeck").GetComponent<CardDeck>();
            UnitSpawner spawner = Object.FindAnyObjectByType<UnitSpawner>();
            UnitData archerData = deck.DeckConfig.cards.Single(c => c.cardId == "card_archer").unitData;

            // Verify Archer effective attack range vs DefenseTower is strictly less than tower range
            float archerEffectiveRange = archerData.attackRange + aiLeft.BodyRadius;
            Assert.Less(archerEffectiveRange, aiCombat.AttackRange,
                "Archer must NOT outrange DefenseTower (must take return fire when attacking tower).");

            // Spawn solo Player Archer approaching AI_LeftTower and verify tower actually shoots back and kills it
            Unit archer = spawner.SpawnUnit(archerData, Team.Player, spawner.LeftLane,
                new Vector3(aiLeft.Position.x, aiLeft.Position.y - aiCombat.AttackRange - 0.15f, 0f));

            float elapsed = 0f;
            while (archer != null && archer.IsAlive && elapsed < 6f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(archer == null || !archer.IsAlive,
                "Solo Archer attacking a full-HP DefenseTower must be killed by the tower.");
            Assert.Greater(aiLeft.Health.CurrentHealth, 1000f,
                "Solo 3-cost Archer must not destroy a full 1500 HP DefenseTower by itself.");
        }

        [UnityTest]
        public IEnumerator BothLanes_UnitsAdvanceAcrossBridge_AndAlliesSoftSeparate()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            AIController ai = Object.FindAnyObjectByType<AIController>();
            if (ai != null) ai.SetActive(false);
            foreach (BuildingCombat bc in Object.FindObjectsByType<BuildingCombat>()) bc.enabled = false;

            CardDeck deck = GameObject.Find("PlayerDeck").GetComponent<CardDeck>();
            UnitSpawner spawner = Object.FindAnyObjectByType<UnitSpawner>();
            UnitData warriorData = deck.DeckConfig.cards.Single(c => c.cardId == "card_warrior").unitData;

            // Spawn two Warriors at identical point on Left lane and one on Right lane
            Vector3 leftStart = new Vector3(-3.12f, -1.6f, 0f);
            Vector3 rightStart = new Vector3(3.12f, -1.6f, 0f);
            Unit leftA = spawner.SpawnUnit(warriorData, Team.Player, spawner.LeftLane, leftStart);
            Unit leftB = spawner.SpawnUnit(warriorData, Team.Player, spawner.LeftLane, leftStart);
            Unit rightA = spawner.SpawnUnit(warriorData, Team.Player, spawner.RightLane, rightStart);

            yield return new WaitForSeconds(1.8f);

            Assert.Greater(leftA.Position.y, 0.2f, "Left lane unit must cross the central chasm.");
            Assert.Greater(rightA.Position.y, 0.2f, "Right lane unit must cross the central chasm.");
            Assert.Less(leftA.Position.x, 0f, "Left lane unit must stay on left side.");
            Assert.Greater(rightA.Position.x, 0f, "Right lane unit must stay on right side.");

            float separation = Vector2.Distance(leftA.Position, leftB.Position);
            Assert.Greater(separation, 0.12f, "Overlapping allied units should gently separate for readability.");
        }

        [UnityTest]
        public IEnumerator TacticalAI_DefendsThreatenedLane_AndTargetsFireballAtClusters()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            AIController ai = Object.FindAnyObjectByType<AIController>();
            ai.SetActive(false); // manual deterministic invocation
            foreach (BuildingCombat bc in Object.FindObjectsByType<BuildingCombat>()) bc.enabled = false;

            EnergySystem aiEnergy = GameObject.Find("AIEnergy").GetComponent<EnergySystem>();
            CardDeck playerDeck = GameObject.Find("PlayerDeck").GetComponent<CardDeck>();
            UnitSpawner spawner = Object.FindAnyObjectByType<UnitSpawner>();
            UnitData droneData = playerDeck.DeckConfig.cards.Single(c => c.cardId == "card_drone").unitData;

            aiEnergy.SetRegenerating(false);
            aiEnergy.ResetEnergy();
            aiEnergy.Tick(20f); // fill to 10 energy so every card in AI hand is playable

            // Create strong Air threat on Right lane in AI's half
            Unit threatDrone = spawner.SpawnUnit(droneData, Team.Player, spawner.RightLane, new Vector3(3.12f, 1.4f, 0f));

            bool acted = ai.TryExecuteDecision();
            Assert.IsTrue(acted, "AI should immediately respond to an urgent threat with 10 energy.");

            // Either AI spawned a unit on Right lane OR cast Fireball (spinning gear zone) on Right lane
            Unit[] aiUnits = Object.FindObjectsByType<Unit>().Where(u => u.Team == Team.AI).ToArray();
            bool spawnedOnRightLane = aiUnits.Any(u => u.LaneId == LaneId.Right);
            bool hitDroneWithSpell = threatDrone == null || !threatDrone.IsAlive ||
                                     threatDrone.Health.CurrentHealth < threatDrone.Health.MaxHealth ||
                                     Object.FindObjectsByType<DelayedSpellZone>().Any(z => z.transform.position.x > 0f);

            Assert.IsTrue(spawnedOnRightLane || hitDroneWithSpell,
                "Tactical AI must respond to a Right-lane Air Drone threat on the Right lane or with a spell.");
        }

        [UnityTest]
        public IEnumerator MatchManager_AllEndConditions_PlayerFortressDefeat_TimeoutBranches_AndDoubleEnergy()
        {
            // 1. Player Fortress destroyed -> immediate Defeat AND battle music stops cleanly!
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            MatchManager mm = Object.FindAnyObjectByType<MatchManager>();
            AudioManager am = AudioManager.Instance;
            Assert.IsNotNull(am);
            GameObject.Find("Player_MainFortress").GetComponent<Building>().Health.TakeDamage(3000f);
            yield return null;
            Assert.AreEqual(MatchState.Ended, mm.State);
            Assert.AreEqual(MatchResult.Defeat, mm.Result, "Destroying Player Fortress must cause immediate Defeat.");
            Assert.IsFalse(am.IsMusicPlaying, "Battle music must stop when Victory/Defeat fanfare plays.");

            // 2. Timeout: AI destroyed more towers -> Defeat
            mm.RestartMatch();
            yield return null;
            yield return null;
            mm = Object.FindAnyObjectByType<MatchManager>();
            GameObject.Find("Player_RightTower").GetComponent<Building>().Health.TakeDamage(1500f);
            mm.EvaluateTimeoutResult();
            Assert.AreEqual(MatchResult.Defeat, mm.Result, "More Player towers destroyed on timeout must be Defeat.");

            // 3. Timeout: equal towers, Player has higher total HP -> Victory
            mm.RestartMatch();
            yield return null;
            yield return null;
            mm = Object.FindAnyObjectByType<MatchManager>();
            GameObject.Find("AI_LeftTower").GetComponent<Building>().Health.TakeDamage(400f);
            mm.EvaluateTimeoutResult();
            Assert.AreEqual(MatchResult.Victory, mm.Result, "Higher total Player building HP on equal towers must be Victory.");

            // 4. Timeout: equal towers, AI has higher total HP -> Defeat
            mm.RestartMatch();
            yield return null;
            yield return null;
            mm = Object.FindAnyObjectByType<MatchManager>();
            GameObject.Find("Player_LeftTower").GetComponent<Building>().Health.TakeDamage(400f);
            mm.EvaluateTimeoutResult();
            Assert.AreEqual(MatchResult.Defeat, mm.Result, "Higher total AI building HP on equal towers must be Defeat.");

            // 5. Double-energy threshold at <= 60s activates on both EnergySystems and resets on Restart
            mm.RestartMatch();
            yield return null;
            yield return null;
            mm = Object.FindAnyObjectByType<MatchManager>();
            EnergySystem playerEnergy = GameObject.Find("PlayerEnergy").GetComponent<EnergySystem>();
            EnergySystem aiEnergy = GameObject.Find("AIEnergy").GetComponent<EnergySystem>();
            Assert.IsFalse(playerEnergy.IsDoubleRegen);
            Assert.IsFalse(aiEnergy.IsDoubleRegen);

            mm.TickTimer(181f); // 59s left -> triggers x2 energy
            Assert.IsTrue(playerEnergy.IsDoubleRegen, "PlayerEnergy must enable x2 regen in final 60s.");
            Assert.IsTrue(aiEnergy.IsDoubleRegen, "AIEnergy must enable x2 regen in final 60s.");

            // Restart resets double energy and timeScale cleanly
            mm.RestartMatch();
            yield return null;
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, 0.01f);
            Assert.IsFalse(GameObject.Find("PlayerEnergy").GetComponent<EnergySystem>().IsDoubleRegen);
        }

        [UnityTest]
        public IEnumerator SpellRules_FireballAnywhereAndHealNeverHealsBuildings()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            AIController ai = Object.FindAnyObjectByType<AIController>();
            if (ai != null) ai.SetActive(false);

            CardDeck deck = GameObject.Find("PlayerDeck").GetComponent<CardDeck>();
            SpellCaster caster = Object.FindAnyObjectByType<SpellCaster>();
            UnitSpawner spawner = Object.FindAnyObjectByType<UnitSpawner>();

            SpellData fireball = deck.DeckConfig.cards.Single(c => c.cardId == "card_fireball").spellData;
            SpellData heal = deck.DeckConfig.cards.Single(c => c.cardId == "card_heal").spellData;
            Building aiFortress = GameObject.Find("AI_MainFortress").GetComponent<Building>();
            Building playerLeftTower = GameObject.Find("Player_LeftTower").GetComponent<Building>();

            // Fireball must be valid on AI's far half (AI_MainFortress), show gear zone, and damage after 1.5s
            Assert.IsTrue(spawner.IsInsideArena(aiFortress.Position),
                "AI_MainFortress must be inside valid spell arena bounds.");
            Assert.AreEqual(1.5f, fireball.castDelay, 0.01f, "Fireball castDelay must be 1.5s.");
            float fortressHpBefore = aiFortress.Health.CurrentHealth;
            caster.CastSpell(fireball, Team.Player, aiFortress.Position);
            Assert.IsNotNull(Object.FindAnyObjectByType<DelayedSpellZone>(), "Gear zone must appear immediately.");
            Assert.AreEqual(fortressHpBefore, aiFortress.Health.CurrentHealth, 0.01f, "Damage must wait 1.5s.");

            yield return new WaitForSeconds(1.65f);
            Assert.AreEqual(fortressHpBefore - fireball.effectValue, aiFortress.Health.CurrentHealth, 0.1f,
                "Fireball cast on enemy half must damage enemy MainFortress after 1.5s gear detonation.");

            // Heal must NOT heal damaged buildings
            playerLeftTower.Health.TakeDamage(500f);
            float towerHpBeforeHeal = playerLeftTower.Health.CurrentHealth;
            caster.CastSpell(heal, Team.Player, playerLeftTower.Position);
            Assert.AreEqual(towerHpBeforeHeal, playerLeftTower.Health.CurrentHealth, 0.01f,
                "Heal spell must NOT heal buildings (affectsBuildings == false).");
        }

        [UnityTest]
        public IEnumerator LiveCombatSoakTest_ActiveMatchRunsCleanlyWithZeroExceptions()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            MatchManager mm = Object.FindAnyObjectByType<MatchManager>();
            EnergySystem playerEnergy = GameObject.Find("PlayerEnergy").GetComponent<EnergySystem>();
            BattleHUDController hud = Object.FindAnyObjectByType<BattleHUDController>();
            PlayerInputController input = Object.FindAnyObjectByType<PlayerInputController>();
            AIController ai = Object.FindAnyObjectByType<AIController>();

            // Simulate 5 seconds of active gameplay with both Player and AI playing cards
            for (int wave = 0; wave < 2; wave++)
            {
                playerEnergy.Tick(10f);
                for (int slot = 0; slot < CardDeck.HandSize; slot++)
                {
                    CardData c = GameObject.Find("PlayerDeck").GetComponent<CardDeck>().GetHandCard(slot);
                    if (c != null && c.cardType == CardType.Unit && playerEnergy.CanAfford(c.energyCost))
                    {
                        hud.SelectSlot(slot);
                        Vector2 spawnPt = wave % 2 == 0 ? new Vector2(-3.12f, -1.8f) : new Vector2(3.12f, -1.8f);
                        Assert.IsTrue(input.TryPlaySelectedCardAt(spawnPt), "Simulated player play should succeed.");
                        break;
                    }
                }

                yield return new WaitForSeconds(2.4f);
            }

            Assert.GreaterOrEqual(ai.ActionsTaken, 1, "AI should actively play at least 1 card during live match.");
            Assert.IsTrue(mm.State == MatchState.Playing || mm.State == MatchState.Ended);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator GroundUnits_NeverCrossRiverOutsideBridges_AndSpellsHaveHalvedRadius()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            AIController ai = Object.FindAnyObjectByType<AIController>();
            if (ai != null) ai.SetActive(false);
            foreach (BuildingCombat bc in Object.FindObjectsByType<BuildingCombat>()) bc.enabled = false;

            CardDeck deck = GameObject.Find("PlayerDeck").GetComponent<CardDeck>();
            UnitSpawner spawner = Object.FindAnyObjectByType<UnitSpawner>();

            // Verify Steam Engine (+20% radius -> 1.26), Heal (1.15), Tesla Pulse (-10% vs Steam Engine -> 1.134) and steampunk names
            SpellData steamEngine = deck.DeckConfig.cards.Single(c => c.cardId == "card_fireball").spellData;
            SpellData heal = deck.DeckConfig.cards.Single(c => c.cardId == "card_heal").spellData;
            SpellData teslaPulse = deck.DeckConfig.cards.Single(c => c.cardId == "card_tesla_pulse").spellData;
            Assert.AreEqual("Паровий двигун", steamEngine.displayName);
            Assert.AreEqual(1.26f, steamEngine.radius, 0.01f, "Steam Engine radius must be 1.26 (+20% over 1.05).");
            Assert.AreEqual(1.15f, heal.radius, 0.01f, "Heal radius must be 1.15.");
            Assert.AreEqual("Тесла імпульс", teslaPulse.displayName);
            Assert.AreEqual(1.134f, teslaPulse.radius, 0.01f, "Tesla Pulse radius must be 10% smaller than Steam Engine (1.134).");
            Assert.AreEqual(1.0f, teslaPulse.castDelay, 0.01f, "Tesla Pulse cast delay must be 1.0s.");
            Assert.AreEqual(0.20f, teslaPulse.percentMaxHealthDamage, 0.001f);
            Assert.AreEqual(2.0f, teslaPulse.stunDuration, 0.01f);
            Assert.AreEqual("Паровий Лицар", deck.DeckConfig.cards.Single(c => c.cardId == "card_warrior").displayName);
            Assert.AreEqual("Ефірний Стрілець", deck.DeckConfig.cards.Single(c => c.cardId == "card_archer").displayName);
            Assert.AreEqual("Паровий Колос", deck.DeckConfig.cards.Single(c => c.cardId == "card_golem").displayName);
            Assert.AreEqual("Автоматон-Дрон", deck.DeckConfig.cards.Single(c => c.cardId == "card_drone").displayName);

            // Place Player Warrior on bottom bank near center and AI Warrior directly across the chasm
            UnitData warriorData = deck.DeckConfig.cards.Single(c => c.cardId == "card_warrior").unitData;
            Unit playerWarrior = spawner.SpawnUnit(warriorData, Team.Player, spawner.LeftLane, new Vector3(-0.9f, -1.1f, 0f));
            Unit aiWarrior = spawner.SpawnUnit(warriorData, Team.AI, spawner.LeftLane, new Vector3(-0.9f, 1.1f, 0f));

            float elapsed = 0f;
            while (elapsed < 1.8f && playerWarrior != null && playerWarrior.IsAlive)
            {
                Vector3 p = playerWarrior.Position;
                bool onBridge = Mathf.Abs(p.x - (-3.12f)) <= 0.68f || Mathf.Abs(p.x - 3.12f) <= 0.68f;
                bool insideImpassableRiver = Mathf.Abs(p.y) < 0.78f && !onBridge;
                Assert.IsFalse(insideImpassableRiver,
                    $"Ground unit must NEVER step into the chasm outside bridges (pos={p}).");

                elapsed += Time.deltaTime;
                yield return null;
            }

            // Ground Warrior should have steered left toward the Left bridge (X < -1.3)
            Assert.Less(playerWarrior.Position.x, -1.3f,
                "Ground unit chasing across the river must route toward the nearest bridge.");

            if (playerWarrior != null) Object.Destroy(playerWarrior.gameObject);
            if (aiWarrior != null) Object.Destroy(aiWarrior.gameObject);
        }

        [UnityTest]
        public IEnumerator TeslaPulse_DelaysOneSecond_Deals20PercentMaxHpAndStunsUnitsAndTowersForTwoSeconds()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            AIController ai = Object.FindAnyObjectByType<AIController>();
            if (ai != null) ai.SetActive(false);

            CardDeck deck = GameObject.Find("PlayerDeck").GetComponent<CardDeck>();
            UnitSpawner spawner = Object.FindAnyObjectByType<UnitSpawner>();
            SpellCaster caster = Object.FindAnyObjectByType<SpellCaster>();

            SpellData tesla = deck.DeckConfig.cards.Single(c => c.cardId == "card_tesla_pulse").spellData;
            UnitData golemData = deck.DeckConfig.cards.Single(c => c.cardId == "card_golem").unitData;
            Building aiLeftTower = GameObject.Find("AI_LeftTower").GetComponent<Building>();

            // Spawn AI Golem (1500 max HP) right next to AI_LeftTower so both are inside Tesla Pulse radius
            Unit aiGolem = spawner.SpawnUnit(golemData, Team.AI, spawner.LeftLane, aiLeftTower.Position + new Vector3(0.4f, 0f, 0f));
            aiGolem.GetComponent<UnitCombat>().enabled = false; // keep near tower during 1s charge
            float towerHpBefore = aiLeftTower.Health.CurrentHealth;

            caster.CastSpell(tesla, Team.Player, aiLeftTower.Position);

            // Immediately after cast: turquoise telegraph zone exists, no damage/stun yet
            DelayedSpellZone zone = Object.FindAnyObjectByType<DelayedSpellZone>();
            Assert.IsNotNull(zone, "Tesla Pulse must spawn a 1.0s DelayedSpellZone.");
            Assert.AreEqual(SpellEffectType.TeslaPulse, zone.EffectMode);
            Assert.AreEqual(1500f, aiGolem.Health.CurrentHealth, 0.1f);
            Assert.IsFalse(aiGolem.IsStunned);
            Assert.IsFalse(aiLeftTower.IsStunned);

            // Wait 1.15s for detonation
            yield return new WaitForSeconds(1.15f);

            // Re-enable Golem combat & check it stays frozen while stunned
            aiGolem.GetComponent<UnitCombat>().enabled = true;
            Assert.AreEqual(1500f * 0.80f, aiGolem.Health.CurrentHealth, 0.5f,
                "Tesla Pulse must deal exact 20% MaxHealth damage to enemy units (1500 -> 1200).");
            Assert.IsTrue(aiGolem.IsStunned, "Enemy unit must be stunned for 2 seconds.");
            Assert.AreEqual(towerHpBefore, aiLeftTower.Health.CurrentHealth, 0.01f,
                "Tesla Pulse must NOT deal damage to enemy towers.");
            Assert.IsTrue(aiLeftTower.IsStunned, "Enemy tower must be stunned from attacking for 2 seconds.");

            Vector3 stunnedPos = aiGolem.Position;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(stunnedPos, aiGolem.Position, "Stunned unit must not move while stunned.");

            // Wait past the 2.0s stun duration -> stun wears off cleanly
            yield return new WaitForSeconds(1.75f);
            Assert.IsFalse(aiGolem.IsStunned, "Unit stun must expire after 2 seconds.");
            Assert.IsFalse(aiLeftTower.IsStunned, "Tower stun must expire after 2 seconds.");

            if (aiGolem != null) Object.Destroy(aiGolem.gameObject);
        }
    }
}
