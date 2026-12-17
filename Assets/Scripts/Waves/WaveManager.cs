using System;
using UnityEngine;
using Towerslop.Enemies;

namespace Towerslop.Waves
{
    /// <summary>
    /// Decides what appears and when. Milestone 4: walkers only, 10 waves
    /// (the fun test), endless harder walker waves after that. Wave data is
    /// deliberately simple so milestone 5 can add runners, tanks and mixes.
    /// </summary>
    public sealed class WaveManager : MonoBehaviour
    {
        public const int EarlyStartBonus = 10;
        const float SpawnInterval = 0.8f;

        EnemySpawner _spawner;
        int _wave;            // last started wave, 0 = none yet
        int _remainingToSpawn;
        int _announcedClear;  // last wave whose clear has been announced
        float _spawnTimer;
        bool _stopped;

        public int Wave => _wave;
        public event Action<int> WaveStarted;
        public event Action<int> WaveCleared;

        public void Init(EnemySpawner spawner)
        {
            _spawner = spawner;
        }

        /// <summary>
        /// Starts the next wave. Starting while the previous wave is still
        /// running pays the early-start bonus; returns it (0 if none).
        /// </summary>
        public int StartNextWave()
        {
            if (_stopped) return 0;

            bool battleInProgress = _remainingToSpawn > 0 || _spawner.Alive.Count > 0;
            int bonus = _wave > 0 && battleInProgress ? EarlyStartBonus : 0;

            _wave++;
            _remainingToSpawn = WalkersForWave(_wave);
            _spawnTimer = 0f;
            WaveStarted?.Invoke(_wave);
            return bonus;
        }

        public void StopForGameOver()
        {
            _stopped = true;
            _remainingToSpawn = 0;
        }

        void Update()
        {
            if (_remainingToSpawn > 0)
            {
                if (_spawnTimer <= 0f)
                {
                    _spawner.SpawnWalker(WalkerHealth(_wave), reward: 5, livesCost: 1);
                    _remainingToSpawn--;
                    _spawnTimer = SpawnInterval;
                }
                _spawnTimer -= Time.deltaTime;
                return;
            }

            if (_wave > 0 && _announcedClear != _wave && _spawner.Alive.Count == 0)
            {
                _announcedClear = _wave;
                WaveCleared?.Invoke(_wave);
            }
        }

        public static int WalkersForWave(int wave) => 8 + 2 * (wave - 1);

        /// <summary>Walker health: 60 base, +10% per wave, per the plan.</summary>
        public static float WalkerHealth(int wave) => 60f * (1f + 0.1f * (wave - 1));
    }
}
