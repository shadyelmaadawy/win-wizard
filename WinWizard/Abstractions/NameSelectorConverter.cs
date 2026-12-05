using Microsoft.DotNet.DesignTools.Designers.Actions;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.ComponentModel.TypeConverter;

namespace WinWizard.Abstractions
{
    /// <summary>
    /// A generic TypeConverter that populates a dropdown list with the names of components 
    /// found within a specific collection of a control.
    /// </summary>
    /// <typeparam name="TControl">The type of the Control owning the collection.</typeparam>
    /// <typeparam name="TItem">The type of items within the collection (e.g., Control, Component).</typeparam>
    public abstract class NameSelectorConverter<TControl, TItem> : StringConverter
        where TControl : Control
    {


        public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext? context) => true;

        /// <summary>
        /// Retrieves the collection of names to be displayed in the property dropdown.
        /// Supports access via both the Property Grid and Designer Action Lists.
        /// </summary>
        public override StandardValuesCollection? GetStandardValues(ITypeDescriptorContext? context)
        {
            TControl? control = null;

            // Try to resolve the control from the Property Grid context
            if (context?.Instance is TControl directControl)
            {
                control = directControl;
            }
            // Try to resolve the control from a DesignerActionList context
            else if (context?.Instance is DesignerActionList actionList)
            {
                control = actionList.Component as TControl;
            }
            else if (context?.Instance is Control childControl)
            {
                control = FindParent(childControl);
            }

            if (control is null)
            {
                var host = (IDesignerHost?)context?.GetService(typeof(IDesignerHost));

                if (host?.RootComponent is TControl root)
                    control = root;
                else
                    control = host?.Container.Components.OfType<TControl>().FirstOrDefault();
            }

            if (control != null)
            {
                // Execute the collection retrieval logic defined in the derived class
                var names = GetItems(control)
                    .ToArray();

                return new StandardValuesCollection(names);
            }

            return base.GetStandardValues(context);
        }
        protected TControl? FindParent(Control? startControl)
        {
            Control? current = startControl;
            while (current != null)
            {
                if (current is TControl target) return target;
                current = current.Parent;
            }
            return null;
        }





        /// <summary>
        /// When overridden in a derived class, returns the specific collection to be enumerated.
        /// </summary>
        /// <param name="control">The instance of the control being queried.</param>
        /// <returns>An enumerable collection of items of type <typeparamref name="TItem"/>.</returns>
        protected abstract IEnumerable<string> GetItems(TControl control);
    }
}
