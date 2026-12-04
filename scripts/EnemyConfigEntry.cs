namespace OptimizedSkinwalkers
{
    using BepInEx.Configuration;
    using System;
    using System.Text;

    public class EnemyConfigEntry
    {
        public Type EnemyType;
        public ConfigEntry<bool> configEntry;
        public string cleanedName;

        private readonly bool defaultValue;

        public EnemyConfigEntry(Type type)
        {
            EnemyType = type;
            cleanedName = GetNameForType(type);
            defaultValue = GetDefaultValue(type);
        }

        public void SetConfigEntry(ConfigFile configFile, string sectionName, string description = "")
        {
            configEntry = configFile.Bind(sectionName, cleanedName, defaultValue, description);
        }

        private string GetNameForType(Type type)
        {
            return type.Name switch
            {
                nameof(BaboonBirdAI) => "Baboon Hawk",
                nameof(ClaySurgeonAI) => "Barber",
                nameof(FlowermanAI) => "Bracken",
                nameof(SandSpiderAI) => "Bunker Spider",
                nameof(ButlerEnemyAI) => "Butler",
                nameof(ButlerBeesEnemyAI) => "Butler Bees",
                nameof(CadaverBloomAI) => "Cadaver Bloom",
                nameof(CadaverGrowthAI) => "Cadaver Growth",
                nameof(SpringManAI) => "Coil-Head",
                nameof(RedLocustBees) => "Circuit Bees",
                nameof(SandWormAI) => "Earth Leviathan",
                nameof(MouthDogAI) => "Eyeless Dog",
                nameof(ForestGiantAI) => "Forest Keeper",
                nameof(DressGirlAI) => "Ghost Girl",
                nameof(GiantKiwiAI) => "Giant Sapsucker",
                nameof(HoarderBugAI) => "Hoarding Bug",
                nameof(BlobAI) => "Hydrogere",
                nameof(JesterAI) => "Jester",
                nameof(BushWolfEnemy) => "Kidnapper Fox",
                nameof(LassoManAI) => "Lasso Man",
                nameof(CaveDwellerAI) => "Maneater",
                nameof(DoublewingAI) => "Manticoil",
                nameof(MaskedPlayerEnemy) => "Masked",
                nameof(NutcrackerEnemyAI) => "Nutcracker",
                nameof(RadMechAI) => "Old Bird",
                nameof(PumaAI) => "Puma",
                nameof(DocileLocustBeesAI) => "Roaming Locusts",
                nameof(CentipedeAI) => "Snare Flea",
                nameof(PufferAI) => "Spore Lizard",
                nameof(StingrayAI) => "Stingray",
                nameof(CrawlerAI) => "Thumper",
                nameof(FlowerSnakeEnemy) => "Tulip Snake",
                _ => GetFixedEnemyName(type.Name)
            };
        }

        private string GetFixedEnemyName(string name)
        {
            StringBuilder stringBuilder = new StringBuilder(name);
            stringBuilder.Replace("AI", "");
            stringBuilder.Replace("Enemy", "");

            string cleaned = stringBuilder.ToString();
            if (string.IsNullOrEmpty(cleaned))
            {
                return name;
            }

            stringBuilder = new StringBuilder();
            stringBuilder.Append(cleaned[0]);

            for (int i = 1; i < cleaned.Length; i++)
            {
                if (char.IsUpper(cleaned[i]))
                {
                    stringBuilder.Append(' ');
                }
                stringBuilder.Append(cleaned[i]);
            }

            return stringBuilder.ToString();
        }

        private bool GetDefaultValue(Type type)
        {
            switch (type.Name)
            {
                case nameof(DoublewingAI):
                case nameof(DocileLocustBeesAI):
                    return false;
                default:
                    return true;
            }
        }
    }
}
