using System;

namespace ConfigurableFire
{
    internal sealed class FireConfigProfile
    {
        private readonly string[] aliases;

        private FireConfigProfile(
            string section,
            string key,
            string displayName,
            string defaultFuel,
            float defaultMaxFuel,
            float defaultStartFuel,
            float defaultFuelTimeToBurn,
            params string[] aliases)
        {
            Section = section;
            Key = key;
            DisplayName = displayName;
            DefaultFuel = defaultFuel;
            DefaultMaxFuel = defaultMaxFuel;
            DefaultStartFuel = defaultStartFuel;
            DefaultFuelTimeToBurn = defaultFuelTimeToBurn;
            this.aliases = aliases;
        }

        public string Section { get; private set; }
        public string Key { get; private set; }
        public string DisplayName { get; private set; }
        public string DefaultFuel { get; private set; }
        public float DefaultMaxFuel { get; private set; }
        public float DefaultStartFuel { get; private set; }
        public float DefaultFuelTimeToBurn { get; private set; }
        public string NoFuelKey { get { return Key + "_NoFuel"; } }
        public string FuelTypeKey { get { return Key + "_FuelType"; } }
        public string MaxFuelKey { get { return Key + "_MaxFuel"; } }
        public string StartFuelKey { get { return Key + "_StartFuel"; } }
        public string FuelTimeToBurnKey { get { return Key + "_FuelTimeToBurn"; } }

        public static readonly FireConfigProfile[] Profiles =
        {
            new FireConfigProfile("01_fire_pit", "fire_pit", "Fire Pit", "Wood", 10f, 1f, 5000f, "fire_pit"),
            new FireConfigProfile("02_bonfire", "bonfire", "Bonfire", "Wood", 10f, 0f, 5000f, "bonfire"),
            new FireConfigProfile("03_hearth", "hearth", "Hearth", "Wood", 20f, 0f, 5000f, "hearth"),
            new FireConfigProfile("04_wood_torch", "wood_torch", "Standing Wood Torch", "Resin", 4f, 2f, 10000f, "groundtorch_wood", "wood_torch"),
            new FireConfigProfile("06_green_torch", "green_torch", "Standing Green Torch", "Guck", 6f, 2f, 20000f, "groundtorch_green", "green_torch"),
            new FireConfigProfile("07_sconce", "sconce", "Sconce", "Resin", 6f, 2f, 20000f, "walltorch", "sconce"),
            new FireConfigProfile("08_brazier", "brazier", "Brazier", "Coal", 5f, 1f, 20000f, "brazier"),
            new FireConfigProfile("09_blue_torch", "blue_torch", "Standing Blue Torch", "GreydwarfEye", 6f, 2f, 20000f, "groundtorch_blue", "blue_torch"),
            new FireConfigProfile("05_iron_torch", "iron_torch", "Standing Iron Torch", "Resin", 6f, 2f, 20000f, "groundtorch_iron", "iron_torch", "groundtorch"),
            new FireConfigProfile("10_hot_tub", "hot_tub", "Hot Tub", "Wood", 10f, 1f, 5000f, "piece_bathtub", "bathtub", "hot_tub", "hottub"),
        };

        public static FireConfigProfile Match(string instanceName)
        {
            string normalizedName = NormalizeName(instanceName);
            for (int i = 0; i < Profiles.Length; i++)
            {
                if (Profiles[i].IsMatch(normalizedName))
                {
                    return Profiles[i];
                }
            }

            return null;
        }

        public static string NormalizeName(string instanceName)
        {
            if (string.IsNullOrEmpty(instanceName))
            {
                return string.Empty;
            }

            return instanceName.Replace("(Clone)", string.Empty).Trim().ToLowerInvariant();
        }

        private bool IsMatch(string normalizedName)
        {
            for (int i = 0; i < aliases.Length; i++)
            {
                if (normalizedName.IndexOf(aliases[i], StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
