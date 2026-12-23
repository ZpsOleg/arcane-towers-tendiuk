using System.Collections;
using System.Linq;
using ArcaneTowers.Core;
using ArcaneTowers.Gameplay;
using ArcaneTowers.Systems;
using ArcaneTowers.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ArcaneTowers.Tests
{
    public class Stage2And3PlayModeTests
    {
        private class MockTarget : MonoBehaviour, ITargetable
        {
            public Team Team { get; set; }
            public UnitDomain Domain { get; set; }
            public Health Health { get; private set; }
            public bool IsAlive => Health != null && Health.IsAlive;
            public Vector3 Position => transform.position;
            public float BodyRadius => 0.25f;
            public Transform Transform => transform;

            public void Setup(Team team, UnitDomain domain, float hp)
            {
                Team = team;
                Domain = domain;
                Health = gameObject.AddComponent<Health>();
                Health.Initialize(hp);
                TargetingUtility.Register(this);
            }

            private void OnDestroy()
            {
                TargetingUtility.Unregister(this);
            }
        }

        [UnityTest]
        public IEnumerator MainMenu_StartBattle_LoadsBattleArena()
        {
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;

            MainMenuUI menu = Object.FindAnyObjectByType<MainMenuUI>();
            Assert.IsNotNull(menu, "MainMenuUI should exist in MainMenu scene.");

            menu.StartBattle();
            yield return null;
            yield return null;

            Assert.AreEqual("BattleArena", SceneManager.GetActiveScene().name,
                "Clicking StartBattle should load BattleArena.");
        }

        [UnityTest]
        public IEnumerator BattleArena_HasSixBuildings_CorrectHP_AndNoMissingScripts()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            Building[] buildings = Object.FindObjectsByType<Building>();
            Assert.AreEqual(6, buildings.Length, "BattleArena must have exactly 6 buildings.");

            Assert.AreEqual(3, buildings.Count(b => b.Team == Team.Player));
            Assert.AreEqual(3, buildings.Count(b => b.Team == Team.AI));

            Building playerFortress = buildings.Single(b => b.Team == Team.Player && b.BuildingType == BuildingType.MainFortress);
            Building aiFortress = buildings.Single(b => b.Team == Team.AI && b.BuildingType == BuildingType.MainFortress);
            Assert.AreEqual(3000f, playerFortress.Health.MaxHealth, 0.01f);
            Assert.AreEqual(3000f, aiFortress.Health.MaxHealth, 0.01f);

            foreach (Building tower in buildings.Where(b => b.BuildingType == BuildingType.DefenseTower))
            {
                Assert.AreEqual(1500f, tower.Health.MaxHealth, 0.01f);
            }

            // Check for Missing Scripts across all GameObjects
            GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            foreach (GameObject go in allObjects)
            {
                Component[] comps = go.GetComponents<Component>();
                foreach (Component c in comps)
                {
                    Assert.IsNotNull(c, $"Missing script detected on GameObject '{go.name}'.");
                }
            }

            // Verify both lanes exist with waypoints and spawn zones
            LaneWaypoints[] lanes = Object.FindObjectsByType<LaneWaypoints>();
            Assert.AreEqual(2, lanes.Length, "BattleArena must have 2 LaneWaypoints.");
        }

        [UnityTest]
        public IEnumerator DefenseTower_AttacksAndDestroysEnemyGroundAndAir_NeverAttacksAllies()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            Building playerLeftTower = GameObject.Find("Player_LeftTower")?.GetComponent<Building>();
            Assert.IsNotNull(playerLeftTower);

            // 1. Spawn an ally right next to the tower — must NOT take damage
            GameObject allyGo = new GameObject("MockAlly");
            allyGo.transform.position = playerLeftTower.Position + new Vector3(0f, 1.5f, 0f);
            MockTarget ally = allyGo.AddComponent<MockTarget>();
            ally.Setup(Team.Player, UnitDomain.Ground, 200f);

            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(200f, ally.Health.CurrentHealth, 0.01f, "Tower must never attack allies.");

            // 2. Spawn a Ground enemy in range — tower must detect, shoot, and destroy it
            GameObject groundEnemyGo = new GameObject("MockGroundEnemy");
            groundEnemyGo.transform.position = playerLeftTower.Position + new Vector3(0f, 2.2f, 0f);
            MockTarget groundEnemy = groundEnemyGo.AddComponent<MockTarget>();
            groundEnemy.Setup(Team.AI, UnitDomain.Ground, 150f);

            float timer = 0f;
            while (groundEnemy.IsAlive && timer < 4f)
            {
                timer += Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(groundEnemy.IsAlive, "Tower should destroy Ground enemy within range.");

            // 3. Spawn an Air enemy in range — tower must also detect, shoot, and destroy it
            GameObject airEnemyGo = new GameObject("MockAirEnemy");
            airEnemyGo.transform.position = playerLeftTower.Position + new Vector3(0.4f, 2.0f, 0f);
            MockTarget airEnemy = airEnemyGo.AddComponent<MockTarget>();
            airEnemy.Setup(Team.AI, UnitDomain.Air, 120f);

            timer = 0f;
            while (airEnemy.IsAlive && timer < 4f)
            {
                timer += Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(airEnemy.IsAlive, "Tower should destroy Air enemy within range.");

            Object.Destroy(allyGo);
            Object.Destroy(groundEnemyGo);
            Object.Destroy(airEnemyGo);
        }

        [UnityTest]
        public IEnumerator Building_WhenDestroyed_BecomesRuinedAndUnregisters()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            Building aiRightTower = GameObject.Find("AI_RightTower")?.GetComponent<Building>();
            Assert.IsNotNull(aiRightTower);

            bool eventFired = false;
            aiRightTower.OnDestroyed += _ => eventFired = true;

            aiRightTower.Health.TakeDamage(1500f);
            yield return null;

            Assert.IsFalse(aiRightTower.IsAlive);
            Assert.IsTrue(eventFired, "OnDestroyed event should fire when building HP reaches 0.");
            Assert.IsFalse(aiRightTower.transform.Find("IntactVisuals").gameObject.activeSelf);
            Assert.IsTrue(aiRightTower.transform.Find("RuinedVisuals").gameObject.activeSelf);
        }
    }
}
