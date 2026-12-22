using System;

namespace Ghost
{
    public enum Tier
    {
        Easy,
        Medium,
        Hard
    }

    public enum AbilityId
    {
        Hack,
        Disguise,
        Jam
    }

    public enum SupportId
    {
        NoiseDampener,
        RouteNotes,
        BurnedBadge
    }

    public enum WeaponId
    {
        GlassCutter,
        SignalJammer,
        FlashCharge,
        LockShim,
        Sidearm,
        ShockProd
    }

    public enum MoveStance
    {
        Crouch,
        Walk,
        Run
    }

    public enum MissionEndReason
    {
        Escaped,
        ChancesDepleted,
        Lockdown
    }

    public enum UiSound
    {
        Hover,
        Click,
        Confirm,
        Back
    }

    [Serializable]
    public class BundleItemInfo
    {
        public string ItemId;
        public string DisplayName;
        public string Description;
    }

    public class Loadout
    {
        public Tier Tier;
        public AbilityId Ability;
        public SupportId Support;
        public WeaponId Weapon;

        public string TierLabel;
        public string ItemCountLabel;
        public string Strategy;
        public BundleItemInfo[] Items;

        public string AbilityName;
        public string AbilityBlurb;
        public string SupportName;
        public string SupportBlurb;
        public string WeaponName;
        public string WeaponBlurb;
    }
}
