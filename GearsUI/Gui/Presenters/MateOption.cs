using System;
using System.Collections.Generic;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Gui.Presenters
{
    public sealed class MateOption
    {
        public MateOption(string caption, Action<GearTrainPresenter, GearComponent> action)
        {
            Caption = caption;
            Action = action;
        }

        public string Caption { get; }
        public Action<GearTrainPresenter, GearComponent> Action { get; }

        public static IReadOnlyList<MateOption> For(GearComponent component)
        {
            var options = new List<MateOption>();
            if (component is InvoluteGearComponent involute)
            {
                options.Add(new MateOption("Add meshed gear", (presenter, gear) => presenter.AddMate(gear, MeshType.Parallel)));
                if (!involute.IsInternal)
                {
                    options.Add(new MateOption("Add rack", (presenter, gear) => presenter.AddMate(gear, MeshType.Rack)));
                    if (!involute.IsHerringbone)
                    {
                        options.Add(new MateOption("Add crossed helical gear", (presenter, gear) => presenter.AddMate(gear, MeshType.CrossedHelical)));
                    }
                }
            }
            else if (component is HypoidGearComponent)
            {
                options.Add(new MateOption("Add hypoid mate", (presenter, gear) => presenter.AddMate(gear, MeshType.Hypoid)));
            }
            else if (component is BevelGearComponent)
            {
                options.Add(new MateOption("Add bevel mate", (presenter, gear) => presenter.AddMate(gear, MeshType.Bevel)));
            }
            else if (component is CycloidalGearComponent)
            {
                options.Add(new MateOption("Add cycloidal mate", (presenter, gear) => presenter.AddMate(gear, MeshType.Cycloidal)));
            }
            else if (component is WormComponent)
            {
                options.Add(new MateOption("Add worm wheel", (presenter, gear) => presenter.AddMate(gear, MeshType.Worm)));
            }
            else if (component is TimingPulleyComponent)
            {
                options.Add(new MateOption("Add belted pulley", (presenter, gear) => presenter.AddBeltedPulley((TimingPulleyComponent)gear)));
            }
            else if (component is SprocketComponent)
            {
                options.Add(new MateOption("Add chained sprocket", (presenter, gear) => presenter.AddChainedSprocket((SprocketComponent)gear)));
            }

            return options.AsReadOnly();
        }
    }
}