using System.ComponentModel;

namespace WinWizard.Components
{
    /// <summary>
    /// Represents a logical grouping within the wizard. 
    /// Inherits from Component to enable designer-side features like automatic naming (e.g., baseWizardGroup1).
    /// </summary>
    [ToolboxItem(false)]                               // Prevents the component from appearing in the Visual Studio Toolbox.
    [DesignTimeVisible(false)]                         // Hides the component from the tray at the bottom of the Form Designer.
    [TypeConverter(typeof(ExpandableObjectConverter))] // Allows property editing within the Property Grid.
    public sealed class BaseWizardGroup : Component
    {
        /// <summary>
        /// Default value used when no title is provided.
        /// </summary>
        private const string DEFAULT_TITLE = "DEFAULT";

        /// <summary>
        /// Backing field for the Title property.
        /// </summary>
        private string? _title;

        /// <summary>
        /// The display title of the group. Defaults to the Designer-assigned name if not explicitly set.
        /// </summary>
        public string Title
        {
            get
            {
                // If title is null/empty and we are in a designer context, return the Site name (e.g., baseWizardGroup1)
                if (string.IsNullOrEmpty(_title) && Site != null)
                    return Site?.Name ?? DEFAULT_TITLE;

                return _title ?? DEFAULT_TITLE;
            }
            set => _title = value;
        }

        /// <summary>
        /// Overridden to capture the Designer's site. 
        /// Used to sync the Title property with the auto-generated component name upon creation.
        /// </summary>
        public override ISite? Site
        {
            get => base.Site;
            set
            {
                base.Site = value;
                // Auto-populate Title with the component's name (e.g., baseWizardGroup1) when first sited in the designer
                if (value != null && string.IsNullOrEmpty(_title))
                {
                    _title = value.Name;
                }
            }
        }

        /// <summary>
        /// Returns the Title for display in collection editors and dropdowns.
        /// </summary>
        public override string ToString() => Title;
    }
}
