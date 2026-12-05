using WinWizard.Components;
using System.Collections.ObjectModel;

namespace WinWizard.Core.Primitives
{
    /// <summary>
    /// A strongly-typed collection of <see cref="BaseWizardGroup"/> objects.
    /// Marked as Serializable to support designer serialization and clipboard operations.
    /// </summary>
    [Serializable]
    public class BaseWizardGroupCollection : Collection<BaseWizardGroup>
    {

    }
}
