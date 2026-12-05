namespace WinWizard.Core.Events
{
    /// <summary>
    /// Provides data for the PageChanged event.
    /// Allows external observers to identify the current page and toggle the 'Next' button's availability.
    /// </summary>
    public sealed class PageChangedEventArgs : EventArgs
    {
        /// <summary>
        /// Gets the index of the newly selected page.
        /// </summary>
        public int PageIndex { get; set; } = -1;

    }
}
