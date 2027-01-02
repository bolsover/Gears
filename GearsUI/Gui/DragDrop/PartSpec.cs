using System;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Gui.DragDrop
{
    public enum PartKind
    {
        Shaft,
        Spur,
        Helical,
        Bevel,
        SpiralBevel,
        ZerolBevel,
        HypoidPinion,
        Worm,
        CycloidalWheel,
        CycloidalPinion,
        TimingPulley,
        Sprocket,
        Rack,
        WormWheel
    }

    /// <summary>A stable palette identity and the model defaults needed to create one part.</summary>
    public sealed class PartSpec
    {
        public const string DragDataFormat = "Bolsover.Gears.PartKey";

        public PartSpec(string key, string group, string caption, PartKind kind,
            BevelGearType? bevelType = null, TimingBeltProfile beltProfile = null,
            ChainSeries? chainSeries = null, CycloidalGearRole? cycloidalRole = null)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("A part needs a key.", nameof(key));
            if (string.IsNullOrWhiteSpace(group)) throw new ArgumentException("A part needs a group.", nameof(group));
            if (string.IsNullOrWhiteSpace(caption)) throw new ArgumentException("A part needs a caption.", nameof(caption));

            Key = key;
            Group = group;
            Caption = caption;
            Kind = kind;
            BevelType = bevelType;
            BeltProfile = beltProfile;
            ChainSeries = chainSeries;
            CycloidalRole = cycloidalRole;
        }

        public string Key { get; }
        public string Group { get; }
        public string Caption { get; }
        public PartKind Kind { get; }
        public BevelGearType? BevelType { get; }
        public TimingBeltProfile BeltProfile { get; }
        public ChainSeries? ChainSeries { get; }
        public CycloidalGearRole? CycloidalRole { get; }
    }
}
