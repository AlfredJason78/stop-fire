using UnityEngine;

public enum UpgradeType { Range, Spread, Pressure, Boots }

// Upgrades only last for the current attempt (see GameData.StartAttempt). A level pays out far less
// than the full shop costs, so the player has to pick which upgrades matter for that level.
//   Level 1: 2 fires  x $15 = $30
//   Level 2: 5 fires  x $15 = $75
//   Level 3: 4 blue   x $25 = $100
//   Whole shop: $335
public static class Upgrades
{
    public class Definition
    {
        public UpgradeType Type;
        public string Name;
        public string Description;
        public int[] Costs;
        public int MaxLevel => Costs.Length;
    }

    public static readonly Definition[] All =
    {
        new Definition { Type = UpgradeType.Range,    Name = "Long Nozzle",   Description = "Water reaches further",         Costs = new[] { 15, 30, 45 } },
        new Definition { Type = UpgradeType.Spread,   Name = "Wide Spray",    Description = "Thicker stream, easier to hit", Costs = new[] { 15, 30, 45 } },
        new Definition { Type = UpgradeType.Pressure, Name = "High Pressure", Description = "Puts fires out faster",         Costs = new[] { 20, 40, 60 } },
        new Definition { Type = UpgradeType.Boots,    Name = "Running Boots", Description = "Move faster",                   Costs = new[] { 10, 25 } },
    };

    static readonly int[] levels = new int[All.Length];

    public static Definition Get(UpgradeType type) => All[(int)type];

    public static int LevelOf(UpgradeType type) => Mathf.Clamp(levels[(int)type], 0, Get(type).MaxLevel);

    public static bool IsMaxed(UpgradeType type) => LevelOf(type) >= Get(type).MaxLevel;

    public static int NextCost(UpgradeType type) => IsMaxed(type) ? 0 : Get(type).Costs[LevelOf(type)];

    public static bool TryBuy(UpgradeType type)
    {
        if (IsMaxed(type) || !GameData.TrySpend(NextCost(type))) return false;
        levels[(int)type]++;
        return true;
    }

    public static void ResetAll() => System.Array.Clear(levels, 0, levels.Length);

    // Gameplay values derived from upgrade levels. Fewer levels than before, so each one counts for more.
    public static float RangeBonus => 2f * LevelOf(UpgradeType.Range);
    public static float SprayRadius => 0.08f + 0.13f * LevelOf(UpgradeType.Spread);
    public static float WidthMultiplier => 1f + 0.6f * LevelOf(UpgradeType.Spread);
    public static float ExtinguishPower => 1f + 0.5f * LevelOf(UpgradeType.Pressure);
    public static float MoveSpeedBonus => 1f * LevelOf(UpgradeType.Boots);
}
