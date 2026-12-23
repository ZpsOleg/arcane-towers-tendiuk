using System.Collections;
using System.Linq;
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
    public class Stage6And7PlayModeTests
    {
        [UnityTest]
        public IEnumerator PlayerInput_ValidPlacementSpawnsUnit_InvalidPointDoesNotSpendEnergy()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            EnergySystem playerEnergy = GameObject.Find("PlayerEnergy").GetComponent<EnergySystem>();
            CardDeck playerDeck = GameObject.Find("PlayerDeck").GetComponent<CardDeck>();
            BattleHUDController hud = Object.FindAnyObjectByType<BattleHUDController>();
            PlayerInputController input = Object.FindAnyObjectByType<PlayerInputController>();
            AIController ai = Object.FindAnyObjectByType<AIController>();
            ai.SetActive(false);

            playerEnergy.SetRegenerating(false);
            playerEnergy.ResetEnergy(); // 5 energy

            // Select slot 0 (Warrior, cost 3)
            hud.SelectSlot(0);
            Assert.AreEqual(0, hud.SelectedSlotIndex);

            // Invalid point on AI half -> must fail and NOT spend energy
            bool invalidResult = input.TryPlaySelectedCardAt(new Vector2(-3.1f, 2.0f));
            Assert.IsFalse(invalidResult);
            Assert.AreEqual(5f, playerEnergy.CurrentEnergy, 0.01f, "Invalid placement must not spend energy.");

            // Valid point inside Player Left Spawn Zone -> must spawn Warrior, spend 3 energy, cycle deck
            CardData playedExpected = playerDeck.GetHandCard(0);
            bool validResult = input.TryPlaySelectedCardAt(new Vector2(-3.1f, -1.7f));
            Assert.IsTrue(validResult);
            Assert.AreEqual(2f, playerEnergy.CurrentEnergy, 0.01f);
            Assert.AreNotEqual(playedExpected, playerDeck.GetHandCard(0), "Deck should cycle after valid play.");

            Unit[] units = Object.FindObjectsByType<Unit>();
            Assert.AreEqual(1, units.Count(u => u.Team == Team.Player));
        }

        [UnityTest]
        public IEnumerator SpellCaster_FireballDamagesOnlyEnemies_HealHealsOnlyAllies()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            AIController ai = Object.FindAnyObjectByType<AIController>();
            ai.SetActive(false);
            foreach (BuildingCombat bc in Object.FindObjectsByType<BuildingCombat>()) bc.enabled = false;

            CardDeck deck = GameObject.Find("PlayerDeck").GetComponent<CardDeck>();
            UnitSpawner spawner = Object.FindAnyObjectByType<UnitSpawner>();
            SpellCaster caster = Object.FindAnyObjectByType<SpellCaster>();

            CardData warriorCard = deck.DeckConfig.cards.Single(c => c.cardId == "card_warrior");
            SpellData fireball = deck.DeckConfig.cards.Single(c => c.cardId == "card_fireball").spellData;
            SpellData heal = deck.DeckConfig.cards.Single(c => c.cardId == "card_heal").spellData;

            Vector3 castPoint = new Vector3(0f, 0f, 0f);
            Unit ally = spawner.SpawnUnit(warriorCard.unitData, Team.Player, spawner.LeftLane, castPoint + new Vector3(-0.6f, 0f, 0f));
            Unit enemyInside = spawner.SpawnUnit(warriorCard.unitData, Team.AI, spawner.LeftLane, castPoint + new Vector3(0.6f, 0f, 0f));
            Unit enemyOutside = spawner.SpawnUnit(warriorCard.unitData, Team.AI, spawner.RightLane, castPoint + new Vector3(fireball.radius + 1.0f, 0f, 0f));

            // Disable unit combat so units don't fight each other during the 1.5s Fireball gear countdown
            ally.GetComponent<UnitCombat>().enabled = false;
            enemyInside.GetComponent<UnitCombat>().enabled = false;
            enemyOutside.GetComponent<UnitCombat>().enabled = false;

            // 1. Fireball by Player at (0,0) -> spawns 1.5s spinning gear zone first, then detonates!
            caster.CastSpell(fireball, Team.Player, castPoint);
            DelayedSpellZone activeGear = Object.FindAnyObjectByType<DelayedSpellZone>();
            Assert.IsNotNull(activeGear, "Fireball must spawn a spinning DelayedSpellZone before exploding.");
            Assert.AreEqual(enemyInside.Health.MaxHealth, enemyInside.Health.CurrentHealth, 0.01f,
                "Fireball must NOT deal instant damage before its 1.5s gear detonation.");

            // Wait for 1.5s gear detonation (keep units pinned at cast positions during test)
            float wait = 0f;
            while (wait < fireball.castDelay + 0.15f)
            {
                if (ally != null) ally.transform.position = castPoint + new Vector3(-0.6f, 0f, 0f);
                if (enemyInside != null) enemyInside.transform.position = castPoint + new Vector3(0.6f, 0f, 0f);
                if (enemyOutside != null) enemyOutside.transform.position = castPoint + new Vector3(fireball.radius + 1.0f, 0f, 0f);
                wait += Time.deltaTime;
                yield return null;
            }

            Assert.AreEqual(ally.Health.MaxHealth, ally.Health.CurrentHealth, 0.01f, "Fireball must NOT damage allies.");
            Assert.Less(enemyInside.Health.CurrentHealth, enemyInside.Health.MaxHealth, "Fireball must damage enemy inside radius after 1.5s delay.");
            Assert.AreEqual(enemyOutside.Health.MaxHealth, enemyOutside.Health.CurrentHealth, 0.01f, "Fireball must NOT damage enemy outside radius.");

            // 2. Damage ally, then cast Heal by Player at (0,0)
            ally.Health.TakeDamage(300f);
            float enemyHpBeforeHeal = enemyInside.Health.CurrentHealth;
            caster.CastSpell(heal, Team.Player, castPoint);

            Assert.Greater(ally.Health.CurrentHealth, ally.Health.MaxHealth - 300f, "Heal must restore ally HP.");
            Assert.AreEqual(enemyHpBeforeHeal, enemyInside.Health.CurrentHealth, 0.01f, "Heal must NOT heal enemies.");
        }

        [UnityTest]
        public IEnumerator AIController_ExecutesDecision_SpawnsUnitAndSpendsOwnEnergy()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            EnergySystem aiEnergy = GameObject.Find("AIEnergy").GetComponent<EnergySystem>();
            EnergySystem playerEnergy = GameObject.Find("PlayerEnergy").GetComponent<EnergySystem>();
            AIController ai = Object.FindAnyObjectByType<AIController>();

            playerEnergy.SetRegenerating(false);
            playerEnergy.ResetEnergy();
            aiEnergy.SetRegenerating(false);
            aiEnergy.ResetEnergy(); // 5 energy

            bool acted = ai.TryExecuteDecision();
            Assert.IsTrue(acted, "AI should play an affordable card.");
            Assert.Less(aiEnergy.CurrentEnergy, 5f, "AI must spend its own energy.");
            Assert.AreEqual(5f, playerEnergy.CurrentEnergy, 0.01f, "AI actions must not affect player energy.");
        }

        [UnityTest]
        public IEnumerator MatchManager_FortressDestructionAndTimeoutTiebreakersAndRestart()
        {
            // 1. Immediate Victory on AI Fortress destroyed
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            MatchManager mm = Object.FindAnyObjectByType<MatchManager>();
            Building aiFortress = GameObject.Find("AI_MainFortress").GetComponent<Building>();
            aiFortress.Health.TakeDamage(3000f);
            yield return null;

            Assert.AreEqual(MatchState.Ended, mm.State);
            Assert.AreEqual(MatchResult.Victory, mm.Result);

            // 2. Restart resets everything cleanly
            mm.RestartMatch();
            yield return null;
            yield return null;

            mm = Object.FindAnyObjectByType<MatchManager>();
            Assert.AreEqual(MatchState.Playing, mm.State);
            Assert.AreEqual(1f, Time.timeScale, 0.01f);
            Assert.Greater(mm.RemainingTime, 235f);

            // 3. Timeout tiebreaker: more destroyed enemy towers -> Victory
            GameObject.Find("AI_LeftTower").GetComponent<Building>().Health.TakeDamage(1500f);
            mm.EvaluateTimeoutResult();
            Assert.AreEqual(MatchResult.Victory, mm.Result);

            // 4. Reload & test Draw on exact tie
            mm.RestartMatch();
            yield return null;
            yield return null;

            mm = Object.FindAnyObjectByType<MatchManager>();
            mm.EvaluateTimeoutResult();
            Assert.AreEqual(MatchResult.Draw, mm.Result);

            // Restore normal timeScale after test
            Time.timeScale = 1f;
        }
    }
}
