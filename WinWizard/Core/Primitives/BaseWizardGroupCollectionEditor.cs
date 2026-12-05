using Microsoft.DotNet.DesignTools.Editors;
using WinWizard.Components;

namespace WinWizard.Core.Primitives
{
    /// <summary>
    /// Custom editor for the BaseWizardGroup collection.
    /// Manages how group instances are created and presented within the Modal Collection Editor.
    /// </summary>
    public sealed class BaseWizardGroupCollectionEditor : CollectionEditor
    {
        /// <summary>
        /// Initializes a new instance of the editor for the specified collection type.
        /// </summary>
        public BaseWizardGroupCollectionEditor(IServiceProvider serviceProvider, Type type)
            : base(serviceProvider, type) { }

        /// <summary>
        /// Defines the allowed types that can be added to the collection.
        /// </summary>
        protected override Type[] CreateNewItemTypes() =>
            new[] { typeof(BaseWizardGroup) };

        /// <summary>
        /// Creates a new instance of BaseWizardGroup when the 'Add' button is clicked in the editor.
        /// </summary>
        protected override object CreateInstance(Type itemType) =>
            new BaseWizardGroup();
    }
}
