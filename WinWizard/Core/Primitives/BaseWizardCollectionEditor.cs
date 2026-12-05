using Microsoft.DotNet.DesignTools.Editors;
using WinWizard.Components;

namespace WinWizard.Core.Primitives
{
    /// <summary>
    /// A custom collection editor for the <see cref="BaseWizard2"/> control.
    /// Extends the standard <see cref="CollectionEditor"/> to provide a specific 
    /// UI for managing <see cref="BaseWizardPage"/> instances at design-time.
    /// </summary>
    public sealed class BaseWizardCollectionEditor : CollectionEditor
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BaseWizardCollectionEditor"/> class.
        /// </summary>
        /// <param name="serviceProvider">The service provider used to retrieve designer services.</param>
        /// <param name="type">The type of the collection to be edited.</param>
        public BaseWizardCollectionEditor(IServiceProvider serviceProvider, Type type)
            : base(serviceProvider, type) { }

        /// <summary>
        /// Defines the types of items that can be created and added to the collection 
        /// from the editor's "Add" dropdown.
        /// </summary>
        /// <returns>An array containing the <see cref="BaseWizardPage"/> type.</returns>
        protected override Type[] CreateNewItemTypes() =>
            new[] { typeof(BaseWizardPage) };

        /// <summary>
        /// Creates a new instance of a wizard page. 
        /// This is called when the user clicks the "Add" button in the collection editor.
        /// </summary>
        /// <param name="itemType">The type of item to create.</param>
        /// <returns>A new instance of <see cref="BaseWizardPage"/>.</returns>
        protected override object CreateInstance(Type itemType) =>
            new BaseWizardPage();

    }
}
