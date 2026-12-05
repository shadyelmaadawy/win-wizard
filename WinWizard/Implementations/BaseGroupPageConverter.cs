using System.Globalization;
using System.ComponentModel;
using System.ComponentModel.Design;

using WinWizard.Components;
using WinWizard.Abstractions;

namespace WinWizard.Implementations
{
    /// <summary>
    /// Provides a dropdown list in the Property Grid to select a BaseWizardGroup reference for a Page.
    /// Converts the selected string (Title) back into a live object reference.
    /// </summary>
    internal sealed class BaseGroupPageConverter : NameSelectorConverter<BaseWizard, BaseWizardGroup>
    {
        /// <summary>
        /// Informs the designer that this converter can handle string-to-object conversions.
        /// </summary>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        {
            if (sourceType == typeof(string)) return true;
            return base.CanConvertFrom(context, sourceType);
        }

        /// <summary>
        /// Converts the selected Title from the dropdown back into the actual BaseWizardGroup instance.
        /// </summary>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            if (value is string title && context != null)
            {
                var wizard = GetWizard(context);
                if (wizard != null)
                    // Locate the group within the wizard's collection that matches the chosen title
                    return wizard.Groups
                        .FirstOrDefault(g => g.Title == title);
            }
            return base.ConvertFrom(context, culture, value);
        }

        /// <summary>
        /// Helper to locate the parent BaseWizard control from the current design-time context.
        /// </summary>
        private BaseWizard? GetWizard(ITypeDescriptorContext context)
        {
            // Try to find the wizard by traversing the control tree (if context is a Control)
            if (context.Instance is Control c)
                return FindParent(c);

            // Fallback: Query the Designer Host to find the BaseWizard component on the current form
            var host = (IDesignerHost?)context.GetService(typeof(IDesignerHost));
            return host?.Container.Components.OfType<BaseWizard>().FirstOrDefault();
        }

        /// <summary>
        /// Populates the dropdown list with Titles from the wizard's Groups collection.
        /// </summary>
        protected override IEnumerable<string> GetItems(BaseWizard control) =>
            control.Groups.Select(grp => grp.Title);
    }
}
