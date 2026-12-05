using System.Globalization;
using System.ComponentModel;
using System.ComponentModel.Design;
using WinWizard.Components;
using WinWizard.Abstractions;

namespace WinWizard.Implementations
{
    /// <summary>
    /// A concrete implementation of the generic name selector specifically for Wizard Pages.
    /// Inherits the ability to resolve the control from either a Property Grid or a Designer Action List.
    /// </summary>
    internal sealed class BaseWizardPageConverter : NameSelectorConverter<BaseWizard, BaseWizardPage>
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
        /// Converts the selected name from the dropdown back into the actual BaseWizardPage instance.
        /// </summary>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            if (value is string name && context != null)
            {
                var wizard = GetWizard(context);
                if (wizard != null)
                    // Locate the page within the wizard's collection that matches the chosen title
                    return wizard.Pages
                        .FirstOrDefault(g => g.Name == name);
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
        /// Retrieves the names of all pages currently registered in the Wizard's Pages collection.
        /// This override targets the specialized collection instead of the standard Controls collection.
        /// </summary>
        /// <param name="control">The <see cref="BaseWizard2"/> instance being queried.</param>
        /// <returns>An IEnumerable of strings containing the unique names of the wizard pages.</returns>
        protected override IEnumerable<string> GetItems(BaseWizard control)
        {
            // Extracts names specifically from the managed Pages collection 
            // to ensure hidden or non-sited pages are still accessible if needed.
            return control.Pages
                .Select(p => p.Name);
        }
    }
}
