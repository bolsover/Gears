namespace Bolsover.Gears.Calculator.Alibre
{
    /// <summary>Where Alibre is configured to save designs (the system option "default save target").</summary>
    public enum AlibreSaveTarget
    {
        /// <summary>The option could not be read or holds a value that is not known.</summary>
        Unknown,

        /// <summary>The Windows file system: the only target that an assembly export can work with.</summary>
        Windows,

        /// <summary>The Alibre Vault.</summary>
        Vault,

        /// <summary>An Alibre AD repository.</summary>
        AdRepository,

        /// <summary>A PDM repository.</summary>
        PdmRepository
    }
}
