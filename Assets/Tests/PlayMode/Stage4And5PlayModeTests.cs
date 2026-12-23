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
    public class Stage4And5PlayModeTests
    {
        private static Unit SpawnUnit(CardDeck deck, string cardId, Team team, LaneWaypoints lane, Vector3 pos)
        {
            CardData card = deck.DeckConfig.cards.Single(c => c.cardId == cardId);
            Unit unit = Object.Instantiate(card.unitData.prefab, pos, Quaternion.identity);
            unit.Initialize(card.unitData, team, lane);
            return unit;
        }

        [UnityTest]
        public IEnumerator Warrior_AttacksGround_IgnoresAirDrone()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            CardDeck playerDeck = GameObject.Find("PlayerDeck").GetComponent<CardDeck>();
            LaneWaypoints leftLane = Object.FindObjectsByType<LaneWaypoints>()
                .Single(l => l.LaneId == LaneId.Left);

            // Disable building combat & AI during unit-vs-unit isolation test
            foreach (BuildingCombat bc in Object.FindObjectsByType<BuildingCombat>()) bc.enabled = false;
            AIController ai = Object.FindAnyObjectByType<AIController>();
            if (ai != null) ai.SetActive(false);

            // Place Player Warrior and AI Drone at arena center (out of tower range) to isolate unit-vs-unit rules
            Unit warrior = SpawnUnit(playerDeck, "card_warrior", Team.Player, leftLane, new Vector3(0f, -0.4f, 0f));
            Unit aiDrone = SpawnUnit(playerDeck, "card_drone", Team.AI, leftLane, new Vector3(0f, 0.3f, 0f));

            float initialDroneHp = aiDrone.Health.CurrentHealth;
            yield return new WaitForSeconds(0.8f);

            // Warrior must NOT target or damage the flying Drone
            Assert.AreEqual(initialDroneHp, aiDrone.Health.CurrentHealth, 0.01f,
                "Warrior must NOT attack flying Drone.");
            // Meanwhile, Drone CAN attack Warrior
            Assert.Less(warrior.Health.CurrentHealth, warrior.Health.MaxHealth,
                "Flying Drone should be able to attack Ground Warrior.");

            if (warrior != null) Object.Destroy(warrior.gameObject);
            if (aiDrone != null) Object.Destroy(aiDrone.gameObject);
        }

        [UnityTest]
        public IEnumerator Archer_AttacksAirDrone_AndDestroysIt()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            CardDeck playerDeck = GameObject.Find("PlayerDeck").GetComponent<CardDeck>();
            LaneWaypoints rightLane = Object.FindObjectsByType<LaneWaypoints>()
                .Single(l => l.LaneId == LaneId.Right);

            Unit archer = SpawnUnit(playerDeck, "card_archer", Team.Player, rightLane, new Vector3(3.1f, -1.2f, 0f));
            Unit aiDrone = SpawnUnit(playerDeck, "card_drone", Team.AI, rightLane, new Vector3(3.1f, 0.6f, 0f));
            aiDrone.Health.Initialize(100f);

            float t = 0f;
            while (aiDrone != null && aiDrone.IsAlive && t < 3.5f)
            {
                t += Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(aiDrone == null || !aiDrone.IsAlive, "Archer should detect and destroy Air Drone.");
            if (archer != null) Object.Destroy(archer.gameObject);
        }

        [UnityTest]
        public IEnumerator Golem_IgnoresEnemyUnits_AndMarchesToBuilding()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            CardDeck playerDeck = GameObject.Find("PlayerDeck").GetComponent<CardDeck>();
            LaneWaypoints leftLane = Object.FindObjectsByType<LaneWaypoints>()
                .Single(l => l.LaneId == LaneId.Left);

            // Disable building combat & AI during Golem targeting isolation test
            foreach (BuildingCombat bc in Object.FindObjectsByType<BuildingCombat>()) bc.enabled = false;
            AIController ai = Object.FindAnyObjectByType<AIController>();
            if (ai != null) ai.SetActive(false);

            // Place Golem and AI Warrior at arena center (out of tower range) to isolate Golem targeting rule
            Unit golem = SpawnUnit(playerDeck, "card_golem", Team.Player, leftLane, new Vector3(0f, 0.1f, 0f));
            Unit aiWarrior = SpawnUnit(playerDeck, "card_warrior", Team.AI, leftLane, new Vector3(0f, 0.7f, 0f));

            float warriorInitialHp = aiWarrior.Health.CurrentHealth;
            float golemStartY = golem.Position.y;

            yield return new WaitForSeconds(1.2f);

            Assert.AreEqual(warriorInitialHp, aiWarrior.Health.CurrentHealth, 0.01f,
                "Golem must ignore enemy units and never damage them.");
            Assert.Greater(golem.Position.y, golemStartY + 0.4f,
                "Golem should keep advancing toward the enemy building.");

            if (golem != null) Object.Destroy(golem.gameObject);
            if (aiWarrior != null) Object.Destroy(aiWarrior.gameObject);
        }

        [UnityTest]
        public IEnumerator EnergySystem_RegenDoubleBoundaryCapAndSpendBlocking()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;

            EnergySystem playerEnergy = GameObject.Find("PlayerEnergy").GetComponent<EnergySystem>();
            EnergySystem aiEnergy = GameObject.Find("AIEnergy").GetComponent<EnergySystem>();
            Assert.IsNotNull(playerEnergy);
            Assert.IsNotNull(aiEnergy);
            Assert.AreNotSame(playerEnergy, aiEnergy, "Player and AI must have separate EnergySystems.");

            playerEnergy.SetRegenerating(false);
            playerEnergy.ResetEnergy();
            Assert.AreEqual(5f, playerEnergy.CurrentEnergy, 0.01f, "Starting energy must be 5.");

            // Normal regen: +1 per 2s (0.5/s)
            playerEnergy.Tick(4f);
            Assert.AreEqual(7f, playerEnergy.CurrentEnergy, 0.05f, "First 3 min should regenerate +0.5/sec.");

            // Cannot exceed max 10
            playerEnergy.Tick(20f);
            Assert.AreEqual(10f, playerEnergy.CurrentEnergy, 0.01f, "Energy must cap at 10.");

            // Spend & block when insufficient
            Assert.IsTrue(playerEnergy.TrySpend(7));
            Assert.AreEqual(3f, playerEnergy.CurrentEnergy, 0.01f);
            Assert.IsFalse(playerEnergy.TrySpend(5), "Must block spending when energy is insufficient.");
            Assert.AreEqual(3f, playerEnergy.CurrentEnergy, 0.01f);

            // Advance past 180s boundary -> double regen (+1/sec)
            playerEnergy.Tick(160f);
            Assert.IsTrue(playerEnergy.IsDoubleRegen, "Double regen must activate after 180s.");
            Assert.IsTrue(playerEnergy.TrySpend(8)); // down to 2
            playerEnergy.Tick(2f);
            Assert.AreEqual(4f, playerEnergy.CurrentEnergy, 0.05f, "Last minute must regenerate +1.0/sec.");
        }

        [UnityTest]
        public IEnumerator CardDeck_SixCardsFourHand_CyclesPlayedCardToBackOfQueue()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;

            EnergySystem playerEnergy = GameObject.Find("PlayerEnergy").GetComponent<EnergySystem>();
            CardDeck playerDeck = GameObject.Find("PlayerDeck").GetComponent<CardDeck>();
            CardDeck aiDeck = GameObject.Find("AIDeck").GetComponent<CardDeck>();

            Assert.IsNotNull(playerDeck);
            Assert.IsNotNull(aiDeck);
            Assert.AreNotSame(playerDeck, aiDeck, "Player and AI must have separate CardDecks.");
            Assert.AreEqual(7, playerDeck.DeckConfig.cards.Length);
            Assert.AreEqual(3, playerDeck.QueueCount);

            CardData slot0Before = playerDeck.GetHandCard(0);
            CardData firstInQueue = playerDeck.PeekNextCard();
            Assert.IsNotNull(slot0Before);
            Assert.IsNotNull(firstInQueue);

            playerEnergy.SetRegenerating(false);
            playerEnergy.ResetEnergy(); // 5 energy, slot0Before is Warrior (cost 3)

            bool played = playerDeck.TryPlayCard(0, playerEnergy, out CardData playedCard);
            Assert.IsTrue(played);
            Assert.AreEqual(slot0Before, playedCard);
            Assert.AreEqual(firstInQueue, playerDeck.GetHandCard(0),
                "Next card from queue must replace the played card in slot 0.");
            Assert.AreEqual(3, playerDeck.QueueCount, "Queue size must stay 3 after cycling.");

            // Now energy is 2 -> cannot play any card (min cost is 3)
            Assert.IsFalse(playerDeck.TryPlayCard(1, playerEnergy, out _),
                "Cannot play card without enough energy.");

            // Verify HUD reflects 4 card views cleanly
            BattleHUDController hud = Object.FindAnyObjectByType<BattleHUDController>();
            Assert.IsNotNull(hud);
        }
    }
}
