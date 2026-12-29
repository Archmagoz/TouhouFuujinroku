namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Spawning
{
    /// <summary>
    /// String keys used by wave scripts to request an enemy type.
    /// Keys match scene filenames without extensions in the level enemy array.
    /// Constants avoid typos and keep scripts free of any <c>PackedScene</c> reference.
    /// </summary>
    public static class EnemyIds
    {
        public const string BlueFairy = "BlueFairy";
        public const string GreenFairy = "GreenFairy";
        public const string RedFairy = "RedFairy";
    }
}
