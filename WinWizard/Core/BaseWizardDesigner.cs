using Microsoft.DotNet.DesignTools.Designers;
using Microsoft.DotNet.DesignTools.Designers.Actions;
using System.ComponentModel;
using System.ComponentModel.Design;

using WinWizard.Components;
using WinWizard.Core.Primitives;
using WinWizard.Implementations;

namespace WinWizard.Core
{
    /// <summary>
    /// Provides design-time support and visual editing features for the BaseWizard2 control.
    /// Handles the creation of the Smart Tag (Action List) and dynamic property conversion.
    /// </summary>
    public sealed partial class BaseWizardDesigner : ControlDesigner
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BaseWizardDesigner"/> class.
        /// </summary>
        public BaseWizardDesigner() : base() { }

        /// <summary>
        /// Gets the collection of Action Lists to be displayed in the control's Smart Tag.
        /// </summary>
        public override DesignerActionListCollection ActionLists =>
            new() { new BaseWizardDesignerActionList(Component) };

        /// <summary>
        /// Defines the visual interaction boundaries for the control within the designer.
        /// By combining Moveable, Visible, and AllSizeable, the control displays a selection border 
        /// and allows the user to both drag the control and resize it from any edge or corner.
        /// </summary>
        public override SelectionRules SelectionRules =>
            SelectionRules.Moveable | // Enables the user to click and drag the control to a new position.
            SelectionRules.Visible | // Displays the selection border and resizing handles around the control.
            SelectionRules.AllSizeable; // Enables resizing from all sides (Top, Bottom, Left, Right) and all corners.

        /// <summary>
        /// Defines the items and logic for the Smart Tag panel (Action List).
        /// </summary>
        private sealed class BaseWizardDesignerActionList : DesignerActionList
        {

            /// <summary>
            /// Service used to refresh the Smart Tag UI panel (e.g., to update the ComboBox when pages are added/removed).
            /// </summary>
            private readonly DesignerActionUIService _uiService;

            /// <summary>
            /// The main designer surface manager used to create, destroy, and manage components within the current form.
            /// </summary>
            private readonly IDesignerHost _designerHost;

            /// <summary>
            /// Service that monitors property changes, allowing the designer to track "dirty" states and sync with the Property Grid.
            /// </summary>
            private readonly IComponentChangeService _componentChangeService;


            /// <summary>
            /// Initializes a new instance of the <see cref="BaseWizardDesignerActionList"/> class 
            /// and retrieves essential design-time services.
            /// </summary>
            /// <param name="component">The <see cref="IComponent"/> (Wizard) instance associated with this action list.</param>
            /// <exception cref="InvalidOperationException">Thrown if required designer services are unavailable.</exception>
            internal BaseWizardDesignerActionList(IComponent component) : base(component)
            {

                // Retrieve the UI service to allow the Smart Tag to expand/collapse or refresh its items dynamically.
                _uiService = (DesignerActionUIService?)GetService(typeof(DesignerActionUIService))
                    ?? throw new InvalidOperationException($"The {nameof(DesignerActionUIService)} could not be resolved. The Smart Tag UI will be unable to refresh.");

                // Retrieve the Host service to handle the creation and destruction of WizardPage components.
                _designerHost = (IDesignerHost?)GetService(typeof(IDesignerHost))
                    ?? throw new InvalidOperationException($"The {nameof(IDesignerHost)} could not be resolved. Component lifecycle management (Add/Remove) is unavailable.");

                // Retrieve the Change service to notify the Visual Studio Designer that the Pages collection has been modified.
                _componentChangeService = (IComponentChangeService?)GetService(typeof(IComponentChangeService))
                    ?? throw new InvalidOperationException($"The {nameof(IComponentChangeService)} could not be resolved. The Designer will not be notified of property changes.");
            }

            /// <summary>
            /// Helper property to access the Pages collection of the underlying Wizard control.
            /// </summary>
            public BaseWizardPageCollection Pages
            {
                get
                {
                    if (Component is not BaseWizard wizard2)
                        throw new InvalidCastException("The associated component is not a valid wizard instance.");

                    return wizard2.Pages;
                }
            }

            /// <summary>
            /// Gets or sets the currently selected page by name. 
            /// Changing this value triggers the Wizard's navigation logic.
            /// </summary>
            [TypeConverter(typeof(BaseWizardPageConverter))]
            public BaseWizardPage? SelectedPage
            {
                get => (Component as BaseWizard)?.SelectedPage;
                set
                {
                    if (!ReferenceEquals(SelectedPage, value))
                        SetProperty(nameof(SelectedPage), value);
                }
            }

            /// <summary>
            /// Adds a new <see cref="BaseWizardPage"/> to the wizard. 
            /// This method handles component creation through the Designer Host to ensure 
            /// the new page is properly sited, named, and registered with the IDE.
            /// </summary>
            public void AddPage()
            {

                // Wrap in a transaction so 'Undo' (Ctrl+Z) reverts the entire addition and selection change.
                using DesignerTransaction transaction = _designerHost.CreateTransaction("Add Wizard Page");

                try
                {
                    // Create the page via IDesignerHost so it receives a unique name and site.
                    var newPage = (BaseWizardPage)_designerHost.CreateComponent(typeof(BaseWizardPage));

                    // Append the new page to the wizard's logical collection.
                    Pages.Add(newPage);

                    // Commit the transaction before selection to ensure the undo-buffer state is captured.
                    transaction.Commit();

                    // Set the newly created page
                    SelectedPage = newPage;

                }
                catch
                {
                    // Roll back all changes if the component creation or addition fails.
                    transaction.Cancel();
                }
                finally
                {
                    // Force the Smart Tag UI to rebuild, reflecting the updated page list and navigation options.
                    _uiService?.Refresh(Component);
                }


            }

            /// <summary>
            /// Removes the currently selected <see cref="BaseWizardPage"/> from the wizard.
            /// Includes logic to adjust the selection to a neighboring page and notifies the IDE 
            /// of the collection change to ensure the form is marked as 'dirty'.
            /// </summary>
            public void RemovePage()
            {
                // Guard against empty collections or invalid selection states.
                if (Pages.Count == 0 || _designerHost == null || _componentChangeService == null || SelectedPage == null)
                    return;

                var pageToRemove = SelectedPage;

                using DesignerTransaction transaction = _designerHost.CreateTransaction("Remove Wizard Page");
                try
                {

                    // Save the index to determine which page should be focused next.
                    var indexToRemove = Pages.IndexOf(pageToRemove);

                    // Notify the ChangeService that the 'Pages' collection is about to be modified.
                    // This is critical for marking the file as changed in Visual Studio.
                    _componentChangeService.OnComponentChanging(this, TypeDescriptor.GetProperties(this)[nameof(Pages)]);

                    // Completely remove the component from the Designer surface and destroy its resources.
                    _designerHost.DestroyComponent(pageToRemove);

                    Pages.Remove(pageToRemove);

                    // Selection logic: Prefer the page at the same index; if we removed the last item, pick the new last item.
                    if (Pages.Count > 0)
                    {
                        int newSelectedIndex = Math.Min(indexToRemove, Pages.Count - 1);
                        SelectedPage = Pages[newSelectedIndex];
                    }
                    else // No pages remain, clear navigation references.
                        SelectedPage = null;

                    // Notify the ChangeService that the modification is complete to finalize serialization.
                    _componentChangeService.OnComponentChanged(this, TypeDescriptor.GetProperties(this)[nameof(Pages)], null, null);

                    transaction.Commit();

                }
                catch
                {
                    // Restore the original state if the removal process is interrupted.
                    transaction.Cancel();
                }
                finally
                {
                    // Refresh the Action List to hide navigation items if the count dropped to zero.
                    _uiService?.Refresh(Component);

                }



            }

            public override DesignerActionItemCollection GetSortedActionItems()
            {

                DesignerActionItemCollection actionItems = new();
                // Primary Actions
                DesignerActionItemCollection basicActions = new()
                {
                    new DesignerActionHeaderItem("Actions"),
                    new DesignerActionMethodItem(this, nameof(AddPage), "Add page", "Actions", "Adds a new page.")
                };
                // Modification Actions
                DesignerActionItemCollection modifyItems = new()
                {
                    new DesignerActionHeaderItem("Modify"),
                    new DesignerActionPropertyItem(nameof(Pages), "Edit Pages", "Pages", "Click to edit the pages list")
                };

                if (Pages.Count > 0)
                {
                    basicActions.Add(new DesignerActionMethodItem(this, nameof(RemovePage), "Remove page", "Actions", "Removes the current select page."));
                    modifyItems.Add(new DesignerActionPropertyItem(nameof(SelectedPage), "View", "Click to navigate between the pages list"));
                }
                actionItems.AddRange(basicActions);
                actionItems.AddRange(modifyItems);

                return actionItems;
            }

            /// <summary>
            /// Updates a property on the underlying component using TypeDescriptor 
            /// to ensure the Designer recognizes the change for persistence and undo functionality.
            /// </summary>
            private void SetProperty(string propName, object value)
            {
                var prop = TypeDescriptor.GetProperties(Component)[propName];
                prop?.SetValue(Component, value);
            }


        }

        protected override void PreFilterProperties(System.Collections.IDictionary properties)
        {
            base.PreFilterProperties(properties);

            // Get the real 'Controls' property
            PropertyDescriptor? controlsProp = properties["Controls"] as PropertyDescriptor;

            if (controlsProp != null)
            {
                // "Shadow" it by creating a new version that is HIDDEN from the Serializer.
                // This stops the Designer from writing 'baseWizard21.Controls.Add(...)' automatically.
                properties["Controls"] = TypeDescriptor.CreateProperty(
                    typeof(BaseWizardDesigner),
                    controlsProp,
                    new DesignerSerializationVisibilityAttribute(DesignerSerializationVisibility.Hidden));
            }
        }


    }
}
