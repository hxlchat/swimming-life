using System;
using UnityEngine;

namespace Conbini
{
    [Serializable]
    public sealed class StoreState
    {
        public const int ShelfCapacity = 12;
        public static readonly int[] Prices = { 12, 20 };
        public int money, speed, sold;
        public int cap = 5;
        public bool worker, expand;
        public int[] stock = new int[2], bag = new int[2];
        public static int Total(int[] items) => items[0] + items[1];
        public bool Valid => cap >= 5 && cap <= 20 && speed >= 0 && speed <= 6 &&
            money >= 0 && sold >= 0 && stock != null && stock.Length == 2 &&
            bag != null && bag.Length == 2 && stock[0] >= 0 && stock[0] <= ShelfCapacity &&
            stock[1] >= 0 && stock[1] <= ShelfCapacity && bag[0] >= 0 && bag[1] >= 0 &&
            Total(bag) <= cap;
        public int Cost(int i) => i == 0 ? cap * 10 : i == 1 ? 55 + speed * 45 : i == 2 ? 100 : 150;
        public bool Complete(int i) => i == 0 ? cap >= 20 : i == 1 ? speed >= 6 : i == 2 ? worker : expand;
        public bool Buy(int i)
        {
            if (i < 0 || i > 3 || Complete(i) || money < Cost(i)) return false;
            money -= Cost(i);
            switch (i)
            {
                case 0: cap = Math.Min(20, cap + 3); break;
                case 1: speed++; break;
                case 2: worker = true; break;
                case 3: expand = true; break;
            }
            return true;
        }
        public bool Pick(int i, int[] carried, int capacity)
        {
            if (i < 0 || i > 1 || (i == 1 && !expand) || Total(carried) >= capacity) return false;
            carried[i]++; return true;
        }
        public bool Restock(int i, int[] carried)
        {
            if (i < 0 || i > 1 || (i == 1 && !expand) || carried[i] <= 0 || stock[i] >= ShelfCapacity) return false;
            carried[i]--; stock[i]++; return true;
        }
        public bool Take(int i)
        {
            if (i < 0 || i > 1 || (i == 1 && !expand) || stock[i] <= 0) return false;
            stock[i]--; return true;
        }
        public void Sell(int i) { money += Prices[i]; sold++; }
        const string Key = "conbini-unity-v1";
        public void Save() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
        public static StoreState Load()
        {
            try { var s = JsonUtility.FromJson<StoreState>(PlayerPrefs.GetString(Key, "")); if (s != null && s.Valid) return s; }
            catch (Exception) { }
            return new StoreState();
        }
    }
}
