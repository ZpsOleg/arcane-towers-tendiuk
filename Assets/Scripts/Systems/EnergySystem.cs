using System;
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Systems
{
    /// <summary>
    /// Manages aether energy regeneration and spending for a single side (Player or AI).
    /// Rules: Max 10, Start 5; +1 per 2s (0.5/s) for first 3 min; +1 per 1s (1.0/s) in last minute.
    /// </summary>
    public class EnergySystem : MonoBehaviour
    {
        [Header("Owner")]
        [SerializeField] private Team ownerTeam = Team.Player;

        [Header("Energy Rules")]
        [SerializeField] private float maxEnergy = 10f;
        [SerializeField] private float startingEnergy = 5f;
        [SerializeField] private float normalRegenPerSecond = 0.5f;
        [SerializeField] private float doubleRegenPerSecond = 1.0f;
        [SerializeField] private float doubleRegenStartElapsedSeconds = 180f;

        [Header("Runtime State")]
        [SerializeField] private float currentEnergy;
        [SerializeField] private float elapsedMatchSeconds;
        [SerializeField] private bool isRegenerating = true;
        [SerializeField] private bool isDoubleRegen;

        public Team OwnerTeam => ownerTeam;
        public float MaxEnergy => maxEnergy;
        public float CurrentEnergy => currentEnergy;
        public int CurrentEnergyInt => Mathf.FloorToInt(currentEnergy);
        public float NormalizedEnergy => maxEnergy > 0f ? Mathf.Clamp01(currentEnergy / maxEnergy) : 0f;
        public bool IsDoubleRegen => isDoubleRegen;
        public float CurrentRegenRate => isDoubleRegen ? doubleRegenPerSecond : normalRegenPerSecond;

        public event Action<float, float> OnEnergyChanged;
        public event Action<bool> OnDoubleRegenChanged;

        private void Awake()
        {
            ResetEnergy();
        }

        private void Update()
        {
            if (!isRegenerating)
            {
                return;
            }

            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            elapsedMatchSeconds += deltaTime;
            if (!isDoubleRegen && elapsedMatchSeconds >= doubleRegenStartElapsedSeconds)
            {
                SetDoubleRegen(true);
            }

            if (currentEnergy < maxEnergy)
            {
                float previous = currentEnergy;
                currentEnergy = Mathf.Min(maxEnergy, currentEnergy + CurrentRegenRate * deltaTime);
                if (!Mathf.Approximately(previous, currentEnergy))
                {
                    OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);
                }
            }
        }

        public void ResetEnergy()
        {
            currentEnergy = Mathf.Clamp(startingEnergy, 0f, maxEnergy);
            elapsedMatchSeconds = 0f;
            isDoubleRegen = false;
            OnDoubleRegenChanged?.Invoke(false);
            OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);
        }

        public void SetRegenerating(bool active)
        {
            isRegenerating = active;
        }

        public void SetDoubleRegen(bool active)
        {
            if (isDoubleRegen == active)
            {
                return;
            }

            isDoubleRegen = active;
            OnDoubleRegenChanged?.Invoke(isDoubleRegen);
        }

        public bool CanAfford(int cost)
        {
            return cost >= 0 && currentEnergy + 0.0001f >= cost;
        }

        public bool TrySpend(int cost)
        {
            if (!CanAfford(cost))
            {
                return false;
            }

            currentEnergy = Mathf.Max(0f, currentEnergy - cost);
            OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);
            return true;
        }
    }
}
