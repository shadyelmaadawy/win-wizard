namespace WinWizard.Core.Events
{
    /// <summary>
    /// Provides data for the event that occurs when the "Previous" button is pressed.
    /// </summary>
    public sealed class PreviousButtonPressedEventArgs : EventArgs
    {
        /// <summary>
        /// Gets or sets a value indicating whether the navigation should be canceled.
        /// </summary>
        public bool Cancel { get; set; } = false;

        /// <summary>
        /// Gets the index of the page currently being displayed.
        /// </summary>
        public int CurrentPageIndex { get; internal set; } = -1;

        /// <summary>
        /// Gets the index of the page the wizard is returning to.
        /// </summary>
        public int PreviousPageIndex { get; internal set; } = -1;
    }
}
