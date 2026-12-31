using System;
using System.Linq;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Gui.Presenters
{
    /// <summary>Chooses the property-grid object for the selected item of a <see cref="GearTrainPresenter"/>.</summary>
    internal sealed class NodePropertiesFactory
    {
        private readonly GearTrainPresenter _presenter;

        public NodePropertiesFactory(GearTrainPresenter presenter)
        {
            _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
        }

        /// <summary>The properties of <paramref name="selected"/>, or null when it has none or is no longer part of the assembly.</summary>
        public object Create(object selected)
        {
            var assembly = _presenter.Assembly;
            var planetary = _presenter.Planetary;
            if (planetary != null) return new PlanetaryNodeProperties(_presenter, planetary);
            if (ReferenceEquals(selected, assembly)) return new DesignCaseNodeProperties(_presenter);

            switch (selected)
            {
                case RackComponent:
                case BevelGearComponent:
                case WormComponent:
                case WormWheelComponent:
                case TimingPulleyComponent:
                case SprocketComponent:
                case CycloidalGearComponent:
                {
                    var component = (GearComponent)selected;
                    var componentMount = assembly.FindMount(component, out _);
                    if (componentMount == null) return null;
                    var relation = assembly.FindDrivingRelation(component);
                    return component switch
                    {
                        RackComponent rack => new RackNodeProperties(_presenter, rack, componentMount, relation),
                        HtdPulleyComponent pulley => new PulleyNodeProperties(_presenter, pulley, componentMount, relation),
                        TimingPulleyComponent pulley => new TimingPulleyNodeProperties(_presenter, pulley, componentMount, relation),
                        SprocketComponent sprocket => new SprocketNodeProperties(_presenter, sprocket, componentMount, relation),
                        CycloidalGearComponent cycloidal => new CycloidalNodeProperties(_presenter, cycloidal, componentMount, relation),
                        HypoidGearComponent hypoid => new HypoidNodeProperties(_presenter, hypoid, componentMount, relation),
                        SpiralBevelGearComponent spiral => new SpiralBevelNodeProperties(_presenter, spiral, componentMount, relation),
                        BevelGearComponent bevel => new BevelNodeProperties(_presenter, bevel, componentMount, relation),
                        WormComponent worm => new WormNodeProperties(_presenter, worm, componentMount, relation),
                        _ => new WormWheelNodeProperties(_presenter, (WormWheelComponent)component, componentMount, relation)
                    };
                }
                case InvoluteGearComponent gear:
                {
                    var mount = assembly.FindMount(gear, out _);
                    return mount switch
                    {
                        null => null,
                        _ => new GearNodeProperties(_presenter, gear, mount, assembly.FindDrivingRelation(gear))
                    };
                }
                case Shaft shaft when assembly.Shafts.Contains(shaft):
                    return new ShaftNodeProperties(_presenter, shaft);
                case TimingBelt belt when assembly.Belts.Contains(belt):
                    return new BeltNodeProperties(belt);
                case RollerChain chain when assembly.Chains.Contains(chain):
                    return new ChainNodeProperties(chain);
                default:
                    return null;
            }
        }
    }
}
