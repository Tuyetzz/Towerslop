using System;

namespace Towerslop.Core
{
    /// <summary>
    /// Money and lives, per the plan: start with 200 and 20 lives. Money is
    /// spent on turrets, kills pay out, escapes cost lives.
    /// </summary>
    public sealed class Economy
    {
        public const int StartingMoney = 200;
        public const int StartingLives = 20;

        public int Money { get; private set; }
        public int Lives { get; private set; }
        public bool IsGameOver => Lives <= 0;

        public event Action Changed;

        public Economy(int startingMoney = StartingMoney, int startingLives = StartingLives)
        {
            Money = startingMoney;
            Lives = startingLives;
        }

        public bool CanAfford(int cost) => Money >= cost;

        public void Add(int amount)
        {
            if (amount <= 0) return;
            Money += amount;
            Changed?.Invoke();
        }

        public bool TrySpend(int amount)
        {
            if (Money < amount) return false;
            Money -= amount;
            Changed?.Invoke();
            return true;
        }

        public void LoseLife(int amount)
        {
            if (amount <= 0) return;
            Lives = Math.Max(0, Lives - amount);
            Changed?.Invoke();
        }

        /// <summary>Admin tool: set the life total directly (0 ends the run).</summary>
        public void SetLives(int lives)
        {
            Lives = Math.Max(0, lives);
            Changed?.Invoke();
        }
    }
}
