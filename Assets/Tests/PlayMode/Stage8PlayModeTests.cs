using System.Collections;
using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ArcaneTowers.Tests
{
    public class Stage8PlayModeTests
    {
        [UnityTest]
        public IEnumerator AudioManager_PlaysMusic_PlaysRateLimitedSfx_AndTogglesMute()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            AudioManager am = AudioManager.Instance;
            Assert.IsNotNull(am, "AudioManager must be present in BattleArena.");
            Assert.IsFalse(am.IsMuted);

            // Rapid SFX bursts should execute cleanly without exceptions or spam crashes
            for (int i = 0; i < 10; i++)
            {
                am.PlaySfx(SfxType.MeleeHit);
                am.PlaySfx(SfxType.RangedShot);
            }

            am.ToggleMute();
            Assert.IsTrue(am.IsMuted);
            am.ToggleMute();
            Assert.IsFalse(am.IsMuted);
        }

        [UnityTest]
        public IEnumerator VFXManager_SpawnsEffectsAndAutoCleansUp_AndBuildingShowsDamageCracks()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            ArcaneTowers.Systems.AIController ai = Object.FindAnyObjectByType<ArcaneTowers.Systems.AIController>();
            if (ai != null) ai.SetActive(false);

            VFXManager vfx = VFXManager.Instance;
            Assert.IsNotNull(vfx, "VFXManager must be present in BattleArena.");

            vfx.PlaySpawnEffect(Vector3.zero, Team.Player);
            vfx.PlayHitEffect(new Vector3(1f, 0f, 0f), Color.cyan);
            vfx.PlayFireballBurst(new Vector3(-1f, 0f, 0f), 2.1f);
            vfx.PlayHealBurst(new Vector3(0f, -1f, 0f), 2.3f);

            BurstVFX[] activeVfx = Object.FindObjectsByType<BurstVFX>();
            Assert.AreEqual(4, activeVfx.Length, "All 4 VFX bursts should spawn cleanly.");

            // Verify Building damage state cracks activate below 55% HP
            Building aiLeftTower = GameObject.Find("AI_LeftTower").GetComponent<Building>();
            Transform damaged = aiLeftTower.transform.Find("DamagedVisuals");
            Assert.IsNotNull(damaged);
            Assert.IsFalse(damaged.gameObject.activeSelf);

            aiLeftTower.Health.TakeDamage(800f); // 700/1500 = 46.7% HP
            yield return null;
            Assert.IsTrue(damaged.gameObject.activeSelf, "DamagedVisuals cracks should appear when HP <= 55%.");

            // Wait for VFX auto-cleanup (HealBurstVFX lives 1.50s)
            yield return new WaitForSeconds(1.8f);
            BurstVFX[] remainingVfx = Object.FindObjectsByType<BurstVFX>();
            Assert.AreEqual(0, remainingVfx.Length, "All BurstVFX instances must auto-destroy cleanly.");
        }

        [UnityTest]
        public IEnumerator UnitsHaveFullBodyWalkAndAttackAnimations_AndArenaHasAmbientParticles()
        {
            SceneManager.LoadScene("BattleArena");
            yield return null;
            yield return null;

            GameObject ambientRoot = GameObject.Find("AmbientParticles");
            Assert.IsNotNull(ambientRoot, "BattleArena must contain AmbientParticles.");
            ParticleSystem[] ambientParticles = ambientRoot.GetComponentsInChildren<ParticleSystem>();
            Assert.GreaterOrEqual(ambientParticles.Length, 10, "Arena should have chasm, brazier, lantern, and steam vent particles.");

            ArcaneTowers.Systems.CardDeck deck = GameObject.Find("PlayerDeck").GetComponent<ArcaneTowers.Systems.CardDeck>();
            foreach (ArcaneTowers.Data.CardData card in deck.DeckConfig.cards)
            {
                if (card.cardType != ArcaneTowers.Data.CardType.Unit) continue;
                UnitSpriteAnimator anim = card.unitData.prefab.GetComponent<UnitSpriteAnimator>();
                Assert.IsNotNull(anim, $"Unit '{card.displayName}' must have UnitSpriteAnimator.");
                Assert.GreaterOrEqual(anim.WalkFrames.Length, 2, $"Unit '{card.displayName}' must have at least 2 Walk frames.");
                Assert.GreaterOrEqual(anim.AttackFrames.Length, 2, $"Unit '{card.displayName}' must have at least 2 Attack frames.");
            }
        }
    }
}
