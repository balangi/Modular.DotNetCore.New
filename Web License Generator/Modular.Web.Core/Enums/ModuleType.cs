namespace Modular.Web.Core.Enums;

/// <summary>Describes whether a module is generally applicable or tied to a product.</summary>
public enum ModuleType
{
    // OtherTyps: Core, Feature, Integration 

    /// <summary>A module that is not restricted to a specific product.</summary>
    General = 0,

    /// <summary>A module whose availability is restricted by a product code and license.</summary>
    ProductSpecific = 1,

    Core = 2,
    Feature = 3,
    Integration = 4
}

