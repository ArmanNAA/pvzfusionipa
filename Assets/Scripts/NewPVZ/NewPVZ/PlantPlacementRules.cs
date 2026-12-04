namespace NewPVZ
{
    public static class PlantPlacementRules
    {
        private const PlantType PuffShroom = (PlantType)8;
        internal const PlantType Cattail = (PlantType)43;
        private const PlantType GloomShroom = (PlantType)42;
        internal const PlantType CoffeeBean = (PlantType)35;
        internal const PlantType FlowerPot = (PlantType)33;
        private const PlantType MagnetShroom = (PlantType)31;
        internal const PlantType Pumpkin = (PlantType)30;
        internal const PlantType SeaShroom = (PlantType)24;
        internal const PlantType Tallnut = PlantType.Tallnut;
        internal const PlantType Spikerock = (PlantType)46;
        internal const PlantType Spikeweed = (PlantType)21;
        internal const PlantType LilyPad = (PlantType)16;
        private const PlantType DoomShroom = (PlantType)15;
        private const PlantType IceShroom = (PlantType)14;
        private const PlantType ScaredyShroom = (PlantType)13;
        private const PlantType HypnoShroom = (PlantType)12;
        internal const PlantType GraveBuster = (PlantType)11;
        private const PlantType FumeShroom = (PlantType)10;
        private const PlantType SunShroom = (PlantType)9;
        internal const PlantType TangleKelp = (PlantType)19;
        internal const PlantType CobCannon = (PlantType)47;

        public static bool IsFusionPlant(PlantType plantType)
        {
            int id = (int)plantType;
            return id >= 1000 && id < 5000;
        }

        public static int GetColumnSpan(PlantType plantType)
        {
            return plantType == CobCannon ? 2 : 1;
        }

        public static PlaceLayer GetPlaceLayer(PlantType plantType)
        {
            return plantType switch
            {
                CoffeeBean => PlaceLayer.Fly,
                Pumpkin => PlaceLayer.Pumpkin,
                FlowerPot => PlaceLayer.Pot,
                LilyPad => PlaceLayer.LilyPad,
                TangleKelp => PlaceLayer.Water,
                SeaShroom => PlaceLayer.Water,
                Cattail => PlaceLayer.Water,
                _ => PlaceLayer.Land,
            };
        }

        public static bool IsMushroom(PlantType plantType)
        {
            return plantType switch
            {
                PuffShroom => true,
                SunShroom => true,
                FumeShroom => true,
                HypnoShroom => true,
                ScaredyShroom => true,
                IceShroom => true,
                DoomShroom => true,
                SeaShroom => true,
                MagnetShroom => true,
                GloomShroom => true,
                _ => false,
            };
        }
    }
}
