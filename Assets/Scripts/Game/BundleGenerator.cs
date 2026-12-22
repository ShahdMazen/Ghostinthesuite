namespace Ghost
{
    public static class BundleGenerator
    {
        public static Loadout[] RollThree() => new[]
        {
            Kit(Tier.Easy, AbilityId.Disguise, "Guards ignore you for 12 seconds.", "Cameras can still see you."),
            PreviewMedium(),
            Kit(Tier.Hard, AbilityId.Jam, "Block both threats for 6 seconds.", "Use it to cross an exposed area.")
        };

        public static Loadout PreviewMedium() =>
            Kit(Tier.Medium, AbilityId.Hack, "Loop camera feeds for 20 seconds.", "Guards can still see you.");

        static Loadout Kit(Tier tier, AbilityId ability, string effect, string tip)
        {
            return new Loadout
            {
                Tier = tier,
                TierLabel = ability.ToString().ToUpperInvariant(),
                Ability = ability,
                AbilityName = ability.ToString(),
                AbilityBlurb = effect,
                ItemCountLabel = "ONE USE",
                Items = new[]
                {
                    new BundleItemInfo { DisplayName = "Q  /  Activate", Description = effect },
                    new BundleItemInfo { DisplayName = "Field note", Description = tip },
                    new BundleItemInfo { DisplayName = "G  /  Decoy", Description = "Three throws. Lure guards away." }
                }
            };
        }
    }
}
