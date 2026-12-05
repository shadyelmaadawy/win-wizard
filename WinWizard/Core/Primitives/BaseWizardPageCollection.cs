using WinWizard.Components;
using System.Collections.ObjectModel;

namespace WinWizard.Core.Primitives
{
    /// <summary>
    /// A specialized collection for managing <see cref="BaseWizardPage"/> instances.
    /// Inherits from <see cref="Collection{T}"/> to provide hooks for the Wizard control 
    /// to react whenever pages are added or removed, both at runtime and design-time.
    /// </summary>
    [Serializable]
    public class BaseWizardPageCollection : Collection<BaseWizardPage>
    {
        /// <summary>
        /// Occurs when a new page is inserted into the collection.
        /// The Wizard control uses this to add the page to its internal Controls hierarchy.
        /// </summary>
        public event EventHandler<BaseWizardPage>? OnPageAdded;

        /// <summary>
        /// Occurs when a page is removed from the collection.
        /// The Wizard control uses this to clean up the visual tree and update selection.
        /// </summary>
        public event EventHandler<BaseWizardPage>? OnPageRemoved;

        protected override void SetItem(int index, BaseWizardPage item)
        {
            base.SetItem(index, item);
        }
        /// <summary>
        /// Inserts a page into the collection at the specified index.
        /// </summary>
        /// <param name="index">The zero-based index at which the item should be inserted.</param>
        /// <param name="item">The <see cref="BaseWizardPage"/> to insert.</param>
        protected override void InsertItem(int index, BaseWizardPage item)
        {
            base.InsertItem(index, item);

            // Notify listeners so it can sync the visual tree.
            // Null check prevents issues during complex designer operations like Copy/Paste.
            if (item != null)
                OnPageAdded?.Invoke(this, item);

        }

        /// <summary>
        /// Removes the page at the specified index from the collection.
        /// </summary>
        /// <param name="index">The zero-based index of the item to remove.</param>
        protected override void RemoveItem(int index)
        {
            //Ensure we aren't attempting to remove an item that doesn't exist.
            if (Items[index] is null)
                return;

            // Capture the reference before it's removed from the base collection 
            // so we can pass it to the event arguments.
            var item = Items.ElementAt(index);

            base.RemoveItem(index);

            // Notify listeners so the Wizard can remove the page from its Controls collection.
            OnPageRemoved?.Invoke(this, item);
        }

    }
}
