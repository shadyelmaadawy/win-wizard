using System.ComponentModel;
using System.Drawing.Design;

using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Windows.Forms.VisualStyles;
using WinWizard.Core.Events;
using WinWizard.Core.Primitives;
using WinWizard.Core;
using WinWizard.Implementations;

namespace WinWizard.Components
{

    /// <summary>
    /// BaseWizard is a container control designed to manage multiple wizard pages.
    /// It provides design-time support via a custom Designer and Action List for easy page navigation.
    /// </summary>
    [ToolboxItem(true)]
    [ToolboxBitmap(typeof(Bitmap))]
    [Designer(typeof(BaseWizardDesigner))]
    public partial class BaseWizard : Control, IComponent
    {
        /// <summary> 
        /// Object used for thread-safe locking during strategy transitions.
        /// </summary>
        private readonly object _syncObject = new();

        /// <summary>
        /// The active navigation strategy (Linear or Branching).
        /// Handles the underlying logic for page transitions and state management.
        /// </summary>
        private INavigateStrategy? _navigateStrategy = null;

        /// <summary>
        /// The current navigation behivor.
        /// </summary>
        private Topology _topology = Topology.Linear;

        /// <summary>
        /// Reactive stream for push-based Next button state updates.
        /// </summary>
        private readonly BehaviorSubject<bool> _nextButtonEnabledSubject = new(false);

        /// <summary>
        /// Reactive stream used as a signal to refresh the UI when the page index changes.
        /// </summary>
        private readonly BehaviorSubject<Unit> _pageChangedSubject = new(Unit.Default);

        /// <summary> 
        /// Container for Rx subscriptions to ensure proper resource cleanup. 
        /// </summary>
        private readonly CompositeDisposable _disposablesBag = new();

        /// <summary>
        /// Dictionary holding visual and logical states for each navigation button.
        /// </summary>
        private readonly Dictionary<Button, ButtonState> _buttonStates = new();

        /// <summary>
        /// Defines the height of the footer area reserved for navigation buttons.
        /// </summary>
        public const short FOOTER_HEIGHT = 36;

        /// <summary>
        /// Color used for the separator line between content and footer.
        /// </summary>
        private Color _separatorColor = Color.LightGray;

        /// <summary> 
        /// Toggles the rendering of the Cancel button.
        /// </summary>
        private bool _abortActionVisible = false;

        /// <summary>
        /// Standard size for all navigation buttons in the footer.
        /// </summary>
        private Size _buttonSize = new Size(94, 23);

        /// <summary>
        /// The logical groups defined within this wizard for branching logic.
        /// </summary>
        private BaseWizardGroupCollection _groups = new();

        /// <summary>
        /// The specific group the user has selected to navigate into.
        /// </summary>
        private BaseWizardGroup? _activeGroup = null;
        /// <summary> 
        /// Backlog collection of pages managed by the wizard.
        /// </summary>
        private BaseWizardPageCollection _pages = new();

        /// <summary>
        /// Text displayed on the Previous button.
        /// </summary>
        private string _preivousActionLabel = "< Previous";

        /// <summary>
        /// Text displayed on the Next button.
        /// </summary>
        private string _nextActionLabel = "Next >";

        /// <summary>
        /// Text displayed on the Abort button.
        /// </summary>
        private string _abortActionLabel = "&Abort";

        /// <summary>
        /// Text displayed on the Next button when on the final page.
        /// </summary>
        private string _completionActionLabel = "&Finalize";


        /// <summary>
        /// Initializes a new instance of the <see cref="BaseWizard"/> class.
        /// </summary>
        public BaseWizard() : base()
        {
            // Default configuration for a smooth UI
            this.Font = Fonts.Default;
            this.DoubleBuffered = true;

            // Wire up internal collection events
            this.Configure();
        }

        /// <summary>
        /// Cleans up resources and unsubscribes from internal events to prevent memory leaks.
        /// </summary>
        /// <param name="disposing">True if managed resources should be disposed.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                // Unsubscribe to ensure the control can be garbage collected
                _pages.OnPageAdded -= Pages_OnPageAdded;
                _pages.OnPageRemoved -= Pages_OnPageRemoved;
            }
            base.Dispose(disposing);
        }

        /// <summary>
        /// Specifies the navigation behavior types.
        /// </summary>
        public enum Topology
        {
            Linear,
            Branching
        }

        /// <summary> 
        /// Internal identifier for navigation buttons.
        /// </summary>
        private enum Button
        {
            Previous,
            Next,
            Abort
        }

        /// <summary>
        /// Defines the contract for navigation strategies, encapsulating state and movement logic.
        /// </summary>
        private interface INavigateStrategy
        {
            /// <summary>
            /// Indicates if the Next action can be executed in the current state. 
            /// </summary>
            bool IsNextActionAvailable { get; }

            /// <summary> 
            /// Indicates if the Previous action can be executed in the current state.
            /// </summary>
            bool IsPreviousActionAvailable { get; }

            /// <summary> 
            /// Returns true if the current page is the final step in the calculated path.
            /// </summary>
            bool IsLastPage { get; }

            /// <summary> 
            /// The specific navigation topology type this strategy implements.
            /// </summary>
            Topology Topology { get; }

            /// <summary> 
            /// Gets or sets the zero-based index of the currently active wizard page.
            /// </summary>
            int? SelectedIndex { get; set; }

            /// <summary> 
            /// Gets or sets the active page control instance.
            /// </summary>
            BaseWizardPage? SelectedPage { get; set; }

            /// <summary> 
            /// Executes the forward navigation logic or finalizes the wizard.
            /// </summary>
            void NextButtonPressed();

            /// <summary> 
            /// Executes the backward navigation logic.
            /// </summary>
            void PreviousButtonPressed();
        }

        /// <summary>
        /// Fires when the Cancel button is pressed.
        /// </summary>
        [Category("Wizard")]
        public event EventHandler? AbortButtonPressed;

        /// <summary>
        /// Fires when the Next button is pressed.
        /// </summary>
        [Category("Wizard")]
        public event EventHandler<NextButtonPressedEventArgs>? NextButtonPressed;

        /// <summary>
        /// Fires when the Previous button is pressed.
        /// </summary>
        [Category("Wizard")]
        public event EventHandler<PreviousButtonPressedEventArgs>? PreviousButtonPressed;

        /// <summary> 
        /// Fires when the Finalize button is clicked (Next button on last page).
        /// </summary>
        [Category("Wizard")]
        public event EventHandler? FinalizeButtonPressed;

        /// <summary> 
        /// Fires when the selection changes, allowing external logic to push button states.
        /// </summary>
        [Category("Wizard")]
        public event EventHandler<PageChangedEventArgs>? OnPageChanged;

        /// <summary>
        /// Adjusts the display area to reserve space for the footer.
        /// </summary>
        public override Rectangle DisplayRectangle
        {
            get
            {
                var overridenRect = ClientRectangle;

                overridenRect.Height -= FOOTER_HEIGHT;

                return overridenRect;

            }
        }


        [Browsable(false)]
        public bool NextButtonState
        {
            get => _nextButtonEnabledSubject.Value;
        }
        /// <summary>
        /// Gets or sets the current navigation topology (Linear/Branching).
        /// </summary>
        [Category("Wizard")]
        [Description("Defines the navigation pattern: Linear (sequential) or Branching (group-based jumps).")]
        public Topology TopologyFlow
        {
            get => _topology;
            set
            {
                if (_topology != value)
                {
                    // Update field and swap the Strategy engine to match the new topology
                    _topology = value;
                    SetNavigateStrategy(value);
                }
            }
        }
        [Category("Wizard")]
        [Description("Collection of logical groups used to manage conditional navigation paths in Branching mode.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Editor(typeof(BaseWizardGroupCollectionEditor), typeof(UITypeEditor))]
        public BaseWizardGroupCollection Groups => _groups;

        /// <summary>
        /// The collection of <see cref="BaseWizardPage"/> objects managed by this wizard.
        /// Content visibility ensures pages are serialized correctly in the Designer.
        /// </summary>
        [Category("Wizard")]
        [Description("The pages collection that linked to the wizard.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Editor(typeof(BaseWizardCollectionEditor), typeof(UITypeEditor))]
        public BaseWizardPageCollection Pages => _pages;

        /// <summary>
        /// Gets or sets the dimensions of the navigation buttons in the footer.
        /// Changing this triggers a recalculation of the button layout.
        /// </summary>
        [Category("Wizard")]
        [Description("Defines the size of the navigation buttons drawn in the footer.")]
        public Size ButtonSize
        {
            get => _buttonSize;
            set
            {
                if (value != _buttonSize)
                {
                    _buttonSize = value;

                    Invalidate();
                }
            }
        }

        /// <summary>
        /// Gets or sets whether the Abort button is displayed in the footer.
        /// </summary>
        [Category("Wizard")]
        [Description("Determines whether the Abort button is rendered and interactive.")]
        public bool IsAbortActionVisible
        {
            get => _abortActionVisible;
            set
            {
                if (value != _abortActionVisible)
                {
                    _abortActionVisible = value;

                    CalcButtonsLocation();

                    Invalidate();
                }
            }
        }

        /// <summary>
        /// Gets or sets the text displayed on the 'Previous' button.
        /// Updates the internal button state and refreshes the display.
        /// </summary>
        [Category("Wizard")]
        [Description("The text label displayed on the previous navigation button.")]
        public string PreviousActionLabel
        {
            get => _preivousActionLabel;
            set
            {
                if (value != _preivousActionLabel)
                {
                    _preivousActionLabel = value;
                    _buttonStates[Button.Previous].DrawenText = value;

                    Invalidate();

                }
            }
        }

        /// <summary>
        /// Text to display on the Next button.
        /// </summary>
        [Category("Wizard")]
        [Description("The text label displayed on the next navigation button.")]
        public string NextActionLabel
        {
            get => _nextActionLabel;
            set
            {
                if (value != _nextActionLabel)
                {

                    _nextActionLabel = value;
                    _buttonStates[Button.Next].DrawenText = value;

                    Invalidate();
                }
            }
        }

        /// <summary>
        /// Gets or sets the text displayed on the 'Abort' button.
        /// Updates the internal button state and refreshes the display.
        /// </summary>
        [Category("Wizard")]
        [Description("Determines whether the Abort button is rendered and interactive.")]
        public string AbortActionLabel
        {
            get => _abortActionLabel;
            set
            {
                if (value != _abortActionLabel)
                {
                    _abortActionLabel = value;
                    _buttonStates[Button.Abort].DrawenText = value;
                    Invalidate();
                }
            }
        }

        /// <summary>
        /// Gets or sets the text for the terminal step button.
        /// </summary>
        [Category("Wizard")]
        [Description("The text label displayed on the primary button when reaching the terminal step.")]
        public string CompletionActionLabel
        {
            get => _completionActionLabel;
            set
            {
                if (value != _completionActionLabel)
                {
                    _completionActionLabel = value;
                    Invalidate();
                }
            }
        }

        /// <summary>
        /// Provides a thread-safe synchronization object for locking critical sections, 
        /// such as navigation strategy transitions.
        /// </summary>
        [Browsable(false)]
        public object SyncObject => _syncObject;


        /// <summary>
        /// The group currently active for branching navigation.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public BaseWizardGroup? ActiveGroup
        {
            get => _activeGroup;
            set
            {
                // Groups are invalid in a simple Linear flow
                if (this.TopologyFlow is not Topology.Branching)
                    throw new InvalidOperationException("Changing requires Branching topology.");

                if (value is null)
                {
                    _activeGroup = null;
                    // Disable progression if a group selection is required but missing
                    this.NextButtonEnabledObs.OnNext(false);

                }
                else if (!ReferenceEquals(value, _activeGroup))
                {
                    _activeGroup = value;
                    // Auto-enable progression once a valid group is assigned
                    this.NextButtonEnabledObs.OnNext(true);
                }
            }
        }
        /// <summary>
        /// Gets or sets the index of the currently active page.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int? SelectedIndex
        {
            get => _navigateStrategy?.SelectedIndex;
            set => _navigateStrategy!.SelectedIndex = value;
        }


        /// <summary>
        /// Gets or sets the active page instance.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [TypeConverter(typeof(BaseWizardPageConverter))]
        public BaseWizardPage? SelectedPage
        {
            get => _navigateStrategy?.SelectedPage;
            set => _navigateStrategy!.SelectedPage = value;
        }

        /// <summary>
        /// A reactive stream that broadcasts whenever the wizard finalize button pressed.
        /// </summary>
        [Browsable(false)]
        public IObservable<Unit> FinalizeButtonObs =>
            Observable.FromEventPattern<EventHandler, EventArgs>(
                h => FinalizeButtonPressed += h,
                h => FinalizeButtonPressed -= h)
            .Select(_ => Unit.Default);

        /// <summary>
        /// A reactive stream that broadcasts the new page index whenever the wizard selection changes.
        /// Wraps the standard <see cref="OnPageChanged"/> event into an observable sequence.
        /// </summary>
        [Browsable(false)]
        public IObservable<int> PageChangedObs =>
            Observable.FromEventPattern<PageChangedEventArgs>(
                h => OnPageChanged += h,
                h => OnPageChanged -= h)
            .Select(e => e.EventArgs.PageIndex);

        /// <summary>
        /// An observer that allows external logic to push a boolean value to enable or disable the 'Next' button state.
        /// Useful for validation-driven UI updates.
        /// </summary>
        [Browsable(false)]
        public IObserver<bool> NextButtonEnabledObs =>
            _nextButtonEnabledSubject;

        /// <summary>
        /// An internal-only observer used to signal that a page transition has occurred, 
        /// triggering a refresh of the footer's visual state.
        /// </summary>
        [Browsable(false)]
        private IObserver<Unit> InternalPageChangedObs =>
            _pageChangedSubject;

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            CalcButtonsLocation();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (IsDisposed || Disposing)
                return;

            base.OnPaint(e);

            Graphics g = e.Graphics;
            var clientRect = ClientRectangle;

            // Draw Footer Separator line ensure proper disposal
            using Pen spreatorPen = new(_separatorColor, 0.5f);

            g.DrawLine(
                spreatorPen,
                clientRect.X,
                clientRect.Bottom - FOOTER_HEIGHT,
                clientRect.Width,
                clientRect.Bottom - FOOTER_HEIGHT
            );

            // Iterate and draw buttons based on their current state and visibility
            foreach (var btnState in _buttonStates.Values)
            {

                if (btnState.DrawRect.IsEmpty)
                    continue;

                // Determine final visual state, Disabled override has priority over Hot/Pressed
                var drawenState = btnState.Enabled ?
                    btnState.State :
                    PushButtonState.Disabled;


                ButtonRenderer.DrawButton(
                    g,
                    btnState.DrawRect,
                    btnState.DrawenText,
                    Fonts.Default,
                    false,
                    drawenState
                );

            }

        }

        /// <summary>
        /// Hooks into the Page collection events to manage control child hierarchy.
        /// </summary>
        private void Configure()
        {

            // Link page collection events to the visual tree sync methods
            Pages.OnPageAdded += Pages_OnPageAdded;
            Pages.OnPageRemoved += Pages_OnPageRemoved;

            // Instantiate the navigation engine based on the default topology
            SetNavigateStrategy(this.TopologyFlow);

            // Seed the button dictionary with initial configurations
            _buttonStates[Button.Abort] = new ButtonState(Button.Abort, AbortActionLabel);
            _buttonStates[Button.Next] = new ButtonState(Button.Next, NextActionLabel);
            _buttonStates[Button.Previous] = new ButtonState(Button.Previous, PreviousActionLabel);

            // Monitor external Next Button enablement signals
            _nextButtonEnabledSubject
                .ObserveOn(SynchronizationContext.Current!)
                .Subscribe(newState =>
                {
                    var nextBtn = _buttonStates[Button.Next];
                    nextBtn.Enabled = newState;

                    this.Invalidate(nextBtn.DrawRect);

                })
                .DisposeWith(_disposablesBag);

            // Refresh the entire footer when the selected page index changes
            _pageChangedSubject
                .ObserveOn(SynchronizationContext.Current!)
                .Subscribe(_ =>
                {
                    bool isLastPage = _navigateStrategy?.IsLastPage ?? false;
                    bool nextActionAvailable = _navigateStrategy?.IsNextActionAvailable ?? false;
                    bool previousActionAvailable = _navigateStrategy?.IsPreviousActionAvailable ?? false;

                    /// Update Next Button logic
                    var nextBtn = _buttonStates[Button.Next];
                    nextBtn.Enabled = nextActionAvailable;

                    /// Toggle label between Next and Completion based on the current step
                    nextBtn.DrawenText = isLastPage
                        ? CompletionActionLabel
                        : NextActionLabel;

                    /// Update Back Button state 
                    _buttonStates[Button.Previous].Enabled = previousActionAvailable;

                    /// Hide Abort button in last page only
                    if (IsAbortActionVisible)
                        _buttonStates[Button.Abort].Enabled = !isLastPage;

                    // Trigger the final OnPageChanged event for the user/viewmodel
                    if (!DesignMode && Pages.Count > 0)
                    {
                        var eventArgs = new PageChangedEventArgs() { PageIndex = (int)SelectedIndex! };

                        OnPageChanged?.Invoke(this, eventArgs);

                    }

                    this.Invalidate();


                })
                .DisposeWith(_disposablesBag); // Managed cleanup


            CalcButtonsLocation();

        }

        /// <summary>
        /// Recalculates button rectangles using a right-to-left stacking logic.
        /// </summary>
        private void CalcButtonsLocation()
        {
            const int spacing = 4;
            const int margin = 8;

            var clientRect = ClientRectangle;

            // Vertical center calculation inside the footer
            int yPoint = clientRect.Bottom - FOOTER_HEIGHT + (FOOTER_HEIGHT - _buttonSize.Height) / 2;
            int currentX = clientRect.Right - margin;

            foreach (var btn in _buttonStates.Values)
            {
                // If Abort button is toggled off, mark its rect as empty to skip it
                if (btn.ButtonAction == Button.Abort && !IsAbortActionVisible)
                {
                    btn.DrawRect = Rectangle.Empty;
                    continue;
                }

                int xPointAnchor = currentX - _buttonSize.Width;
                btn.DrawRect = new Rectangle(
                    xPointAnchor,
                    yPoint,
                    _buttonSize.Width,
                    _buttonSize.Height
                );
                currentX = xPointAnchor - spacing; // Update anchor for the next button to the left
            }
        }

        /// <summary>
        /// Handles logic when a page is added to the collection, 
        /// ensuring it is added to the Control hierarchy and selected.
        /// </summary>
        private void Pages_OnPageAdded(object? sender, BaseWizardPage e)
        {

            if (e.Parent != this)
            {
                /// Add the control to the visual tree
                Controls.Add(e);

                if (Pages.Count == 1)
                {
                    /// This is our first page, set it to as an active page.
                    /// This is to make it synced with the visual studio designer
                    this.SelectedIndex = 0;
                    this.SelectedPage = e;

                }
            }


        }

        /// <summary>
        /// Handles logic when a page is removed, updating selection to the previous page.
        /// </summary>
        private void Pages_OnPageRemoved(object? sender, BaseWizardPage e)
        {
            // Remove from the visual tree
            Controls.Remove(e);

            bool pagesIsEmpty = Pages.Count == 0;

            if (pagesIsEmpty)
            {

                SelectedIndex = null;
                SelectedPage = null;


            }
            else // There is pages to show.
            {
                if (SelectedIndex is not null)
                {

                    // no need for - 1 with pages count because the page is already removed in this stage
                    int newSelectedIndex = Math.Min((int)SelectedIndex!, Pages.Count);
                    if (SelectedIndex > newSelectedIndex)
                        SelectedIndex = newSelectedIndex;
                }

            }

        }

        /// <summary>
        /// Thread-safe method to swap out the navigation logic engine.
        /// </summary>
        private void SetNavigateStrategy(Topology topologyFlow)
        {

            lock (this.SyncObject)
            {

                if (_navigateStrategy is not null)
                    _navigateStrategy = null;
                // Choose strategy based on the current topology flow
                switch (topologyFlow)
                {
                    case Topology.Linear:
                        _navigateStrategy = new LinearNavigateStrategy(this);
                        break;
                    case Topology.Branching:
                        _navigateStrategy = new BranchingNavigateStrategy(this);
                        break;
                }

            }

        }


        /// <summary>
        /// Handles the mouse-down interaction for the footer buttons.
        /// Identifies which button was clicked and orchestrates the corresponding 
        /// navigation action or event trigger.
        /// </summary>
        /// <param name="e">A <see cref="MouseEventArgs"/> containing the hit-test coordinates.</param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            // Safety check: ignore interactions if the control is being destroyed
            if (IsDisposed || Disposing)
                return;

            base.OnMouseDown(e);

            // Iterate through all navigation buttons to find the target of the click
            foreach (var btnState in _buttonStates.Values)
            {
                // Ignore buttons that are logically disabled (e.g., Back on the first page)
                if (!btnState.Enabled)
                    continue;

                // Perform a Hit-Test: check if the mouse click occurred within the button's rectangle
                if (btnState.DrawRect.Contains(e.Location))
                {
                    // Update the visual state to 'Pressed' and force a redraw of that specific button
                    btnState.State = PushButtonState.Pressed;
                    Invalidate(btnState.DrawRect);

                    // Execute the logical operation associated with the clicked button
                    switch (btnState.ButtonAction)
                    {
                        case Button.Abort:
                            AbortButtonPressed?.Invoke(this, EventArgs.Empty);
                            break;
                        case Button.Next:
                            _navigateStrategy?.NextButtonPressed();
                            break;

                        case Button.Previous:
                            _navigateStrategy?.PreviousButtonPressed();
                            break;
                    }

                    // Exit loop early as only one button can be clicked at a time
                    break;
                }
            }
        }

        /// <summary>
        /// Handles the mouse-up interaction to transition buttons from 'Pressed' back to 'Hot' or 'Normal'.
        /// </summary>
        /// <param name="e">A <see cref="MouseEventArgs"/> containing the release coordinates.</param>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (IsDisposed || Disposing)
                return;

            base.OnMouseUp(e);

            foreach (var btnState in _buttonStates.Values)
            {
                // Determine the next state: if the mouse is still over the button, it remains 'Hot'
                var newState = btnState.DrawRect.Contains(e.Location) ?
                    PushButtonState.Hot : PushButtonState.Normal;

                // only invalidate the button's specific area if the state actually changed
                if (btnState.State != newState)
                {
                    btnState.State = newState;
                    Invalidate(btnState.DrawRect);
                }
            }
        }

        /// <summary>
        /// Monitors mouse movement to provide real-time visual feedback (Hover effects).
        /// </summary>
        /// <param name="e">A <see cref="MouseEventArgs"/> containing the current cursor position.</param>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (IsDisposed || Disposing)
                return;

            base.OnMouseMove(e);

            bool needsRedraw = false;

            foreach (var btnState in _buttonStates.Values)
            {
                // Ignore buttons that are logically disabled (e.g., Preivous on the first page)
                if (!btnState.Enabled)
                    continue;

                // Hit-test to check if the cursor has entered or exited a button's rectangle
                var newState = btnState.DrawRect.Contains(e.Location) ?
                    PushButtonState.Hot :
                    PushButtonState.Normal;

                // flag for redraw only on state transitions to optimize CPU usage
                if (btnState.State != newState)
                {
                    btnState.State = newState;
                    needsRedraw = true;
                }
            }

            // Efficient Redrawing: only triggers the GDI+ pipeline if a visual change is required
            if (needsRedraw)
                Invalidate();
        }

        /// <summary>
        /// Resets all navigation buttons to their 'Normal' state when the mouse cursor leaves the control area.
        /// </summary>
        /// <param name="e">An <see cref="EventArgs"/> that contains no event data.</param>
        protected override void OnMouseLeave(EventArgs e)
        {
            if (IsDisposed || Disposing)
                return;

            base.OnMouseLeave(e);

            // Ensure no button remains in a 'Hot' or 'Hover' state after the mouse is gone
            foreach (var btnState in _buttonStates.Values)
                btnState.State = PushButtonState.Normal;

            // Force a full redraw of the footer area to reflect the state reset
            Invalidate();
        }
        private class ButtonState(Button btnAction, string drawenText)
        {
            /// <summary>
            /// The logical type of the button (Next, Back, etc.).
            /// </summary>
            internal Button ButtonAction { get; } = btnAction;
            /// <summary>
            /// The GDI+ drawing area for this button.
            /// </summary>
            internal Rectangle DrawRect { get; set; } = Rectangle.Empty;
            /// <summary>
            /// The current visual state (Normal, Hot, Pressed).
            /// </summary>
            internal PushButtonState State { get; set; } = PushButtonState.Normal;
            /// <summary>
            /// The text string to be rendered on the button.
            /// </summary>
            internal string DrawenText { get; set; } = drawenText;
            /// <summary>
            /// Whether the button is currently interactive.
            /// </summary>
            internal bool Enabled { get; set; } = true;
        }

        /// <summary>
        /// Base class for navigation strategies, providing common index-to-page sync logic.
        /// </summary>
        private abstract class BaseWizardNavigateStrategy : INavigateStrategy
        {

            /// <summary> 
            /// Internal index of the currently active page. 
            /// </summary>
            private int? _selectedIndex = null;

            /// <summary>
            /// Reference to the currently displayed wizard page.
            /// </summary>
            private BaseWizardPage? _selectedPage = null;

            /// <summary>
            /// Weak reference to the parent wizard to avoid circular memory leaks.
            /// </summary>
            protected WeakReference<BaseWizard> _wizard;

            /// <summary>
            /// The topology type this strategy represents.
            /// </summary>
            public abstract Topology Topology { get; }

            internal BaseWizardNavigateStrategy(BaseWizard baseWizard)
            {
                _wizard = new WeakReference<BaseWizard>(baseWizard);
            }

            /// <summary>
            /// Gets or sets the index of the currently active page.
            /// </summary>
            public int? SelectedIndex
            {
                get => _selectedIndex;
                set
                {
                    if (value is null && _selectedIndex is not null)
                    {
                        _selectedIndex = value;
                        SelectedPage = null;
                    }
                    if (value is not null && SelectedIndex != value)
                    {
                        if (value > Pages.Count - 1)
                            throw new ArgumentOutOfRangeException(nameof(value), $"The index {value} is outside the bounds of the Pages collection (0 to {Pages.Count - 1}).");

                        _selectedIndex = value;

                        // Synchronize the visual page with this new index
                        SetActivePageByIndex((int)value);

                    }
                }
            }

            /// <summary>
            /// Gets or sets the active page instance.
            /// </summary>
            public BaseWizardPage? SelectedPage
            {
                get => _selectedPage;
                set
                {
                    if (value is null && _selectedPage is not null)
                    {
                        _selectedPage = value;
                        SelectedIndex = null;
                    }
                    else if (value is not null && !ReferenceEquals(value, SelectedPage))
                    {
                        //// Ensure the page belongs to this wizard
                        if (!Pages.Contains(value))
                            throw new InvalidOperationException("The specified page does not belong to this Wizard instance's page collection.");

                        _selectedPage = value;
                        // Synchronize the index with this new page object
                        SetActivePageByRef(value);
                    }
                }
            }

            /// <summary>
            /// Safety access to the wizard's page collection.
            /// </summary>
            protected BaseWizardPageCollection Pages
            {
                get
                {
                    if (!_wizard.TryGetTarget(out var wizardControl))
                        return [];

                    return wizardControl.Pages;
                }
            }

            /// <summary>
            /// Whether the Next action is valid in the current state.
            /// </summary>
            public bool IsNextActionAvailable { get; protected set; } = true;

            /// <summary>
            /// Whether the Back action is valid in the current state.
            /// </summary>
            public bool IsPreviousActionAvailable { get; protected set; } = false;

            /// <summary>
            /// Whether the current page is the end of the calculated path.
            /// </summary>
            public bool IsLastPage { get; protected set; } = false;

            internal static BaseWizardNavigateStrategy GetStrategy(Topology topologyFlow, BaseWizard wizardControl)
            {
                return topologyFlow switch
                {
                    Topology.Linear => new LinearNavigateStrategy(wizardControl),
                    Topology.Branching => new BranchingNavigateStrategy(wizardControl),
                    _ => throw new InvalidOperationException()
                };
            }

            public abstract void NextButtonPressed();

            public abstract void PreviousButtonPressed();

            /// <summary>
            /// Internal helper to switch pages based on index.
            /// </summary>
            protected virtual void SetActivePageByIndex(int PageIndex)
            {
                var pageRef = this.Pages[PageIndex] ??
                    throw new NullReferenceException(nameof(PageIndex));

                this.SetActivePageByRef(pageRef);

            }

            /// <summary>
            /// Internal helper to swap visual visibility of wizard pages.
            /// </summary>
            protected virtual void SetActivePageByRef(BaseWizardPage pageRef)
            {

                SelectedPage = pageRef;

                SelectedIndex = this.Pages.IndexOf(pageRef);

                // Visual Swap Logic
                pageRef.BringToFront();

            }

        }

        /// <summary>
        /// Implementation of sequential (Linear) navigation logic (1 -> 2 -> 3).
        /// </summary>

        private sealed class LinearNavigateStrategy(BaseWizard baseWizard) : BaseWizardNavigateStrategy(baseWizard)
        {

            public override Topology Topology => Topology.Linear;

            /// <summary> 
            /// Simply moves the index forward by 1 or fires Finalize at the end. 
            /// </summary>
            public override void NextButtonPressed()
            {
                if (!_wizard.TryGetTarget(out var wizardControl))
                    return;

                // Completion logic: If already at last page, finalize the wizard
                if (SelectedIndex == Pages.Count - 1) // Are we in the last page?
                {
                    // Trigger completion event if on the terminal step
                    wizardControl.FinalizeButtonPressed?.Invoke(this, EventArgs.Empty);
                    return;
                }

                int currentIndex = (int)SelectedIndex!;

                NextButtonPressedEventArgs nextEventArgs = new()
                {
                    NextPageIndex = currentIndex + 1,
                    CurrentPageIndex = currentIndex
                };


                wizardControl.NextButtonPressed?.Invoke(this, nextEventArgs);
                // Abort if user logic canceled the transition
                if (nextEventArgs.Cancel)
                    return;

                SelectedIndex = nextEventArgs.NextPageIndex;

                // Refresh navigation flags
                this.IsLastPage = (SelectedIndex == Pages.Count - 1);

                this.IsPreviousActionAvailable = (SelectedIndex > 0);

                // this will trigger the Page changes workflow
                wizardControl.InternalPageChangedObs.OnNext(Unit.Default);

            }

            /// <summary>
            /// Simply moves the index backward by 1.
            /// </summary>
            public override void PreviousButtonPressed()
            {

                if (!_wizard.TryGetTarget(out var wizardControl))
                    return;

                // Logic to retreat to the preceding step
                if (SelectedIndex > 0)
                {
                    int currentIndex = (int)SelectedIndex!;

                    PreviousButtonPressedEventArgs previousEventArgs = new()
                    {
                        CurrentPageIndex = currentIndex,
                        PreviousPageIndex = currentIndex - 1
                    };

                    wizardControl.PreviousButtonPressed?.Invoke(this, previousEventArgs);
                    if (previousEventArgs.Cancel)
                        return;

                    // this will trigger the Page changes workflow
                    SelectedIndex = currentIndex - 1;

                    // Re-calculating flags after backward movement
                    this.IsLastPage = (SelectedIndex == Pages.Count - 1);
                    this.IsPreviousActionAvailable = (SelectedIndex > 0);

                    // this will trigger the Page changes workflow
                    wizardControl.InternalPageChangedObs.OnNext(Unit.Default);

                }

            }

        }

        /// <summary>
        /// Implementation of Group-based navigation logic with Jumps into active groups.
        /// </summary>
        private sealed class BranchingNavigateStrategy(BaseWizard baseWizard) : BaseWizardNavigateStrategy(baseWizard)
        {
            public override Topology Topology => Topology.Branching;

            /// <summary> 
            /// Navigation logic that accounts for Common pages and dynamic Groups.
            /// </summary>
            public override void NextButtonPressed()
            {
                // Ensure the Wizard control is still alive in memory
                if (!_wizard.TryGetTarget(out var wizardControl))
                    return;

                // Conditional Logic: Finalize or Advance
                if (this.IsLastPage)// Are we in the last page?
                {
                    // Trigger completion event if on the terminal step
                    wizardControl.FinalizeButtonPressed?.Invoke(this, EventArgs.Empty);
                    return;
                }

                int currentIndex = (int)SelectedIndex!;

                // Identify the boundary of Common pages (those with no group)
                var lastCommonPageIndex = this.Pages
                   .TakeWhile(p => p.Group == null)
                   .Count() - 1;

                int nextIndex = -1;
                bool isLastPage = false;
                bool nextActionAvailable = false;
                bool previousActionAvailable = false;
                // Navigating within the Common pages sequence
                if (currentIndex < lastCommonPageIndex)
                {

                    nextIndex = currentIndex + 1;
                    isLastPage = false;

                    // Next is available if more common pages exist OR if there's an active group to jump into
                    nextActionAvailable = !(nextIndex == lastCommonPageIndex) || wizardControl.ActiveGroup != null;
                    previousActionAvailable = (nextIndex > 0);

                }
                else // Transitioning from Common to Group OR navigating within the Group
                {

                    // Filter pages that belong strictly to the currently active group
                    var groupPages = this.Pages
                        .Where(wizardPage => wizardPage.Group is not null)
                        .Where(wizardPage => ReferenceEquals(wizardPage.Group, wizardControl.ActiveGroup));

                    // Filter pages that belong strictly to the currently active group
                    var lastPageGroupIndex = this.Pages.IndexOf(groupPages.Last());

                    // If at the end of Common pages, jump to the first page of the Active Group
                    if (currentIndex == lastCommonPageIndex)
                        nextIndex = this.Pages.IndexOf(groupPages.First());
                    // If already inside the group, proceed to the next page in sequence
                    else if (currentIndex < lastPageGroupIndex)
                        nextIndex = currentIndex + 1;

                    // Update flags based on the new group position
                    isLastPage = nextIndex == lastPageGroupIndex;
                    nextActionAvailable = nextIndex <= lastPageGroupIndex;
                    previousActionAvailable = nextIndex > 0;

                }
                // Prepare event args to allow external cancellation or index override
                var args = new NextButtonPressedEventArgs
                {
                    CurrentPageIndex = currentIndex,
                    NextPageIndex = nextIndex
                };

                // Trigger external event (useful for validation logic)
                wizardControl.NextButtonPressed?.Invoke(this, args);
                if (args.Cancel)
                    return;

                // Safety check to prevent UI breakage on invalid logic paths
                if (nextIndex == -1)
                    throw new Exception("Invalid Navigation, Could not determine the next page index.");


                // Perform the actual selection change
                this.SelectedIndex = nextIndex;

                // Synchronize UI properties
                this.IsLastPage = isLastPage;
                this.IsNextActionAvailable = nextActionAvailable;
                this.IsPreviousActionAvailable = previousActionAvailable;

                // Notify the internal observer to refresh the Page view
                wizardControl.InternalPageChangedObs.OnNext(Unit.Default);
            }

            /// <summary>
            /// Handles reverse navigation, jumping back from a group's start to the common sequence.
            /// </summary>
            public override void PreviousButtonPressed()
            {

                if (!_wizard.TryGetTarget(out var wizardControl))
                    return;

                int currentIndex = (int)SelectedIndex!;

                // Identify the boundary of Common pages
                var lastCommonPageIndex = this.Pages
                    .TakeWhile(p => p.Group == null)
                    .Count() - 1;

                int prevIndex = -1;
                bool isLastPage = false;
                bool nextActionAvailable = true;
                bool previousActionAvailable = false;

                // Navigating within or into Common pages
                if (currentIndex <= lastCommonPageIndex)
                {
                    prevIndex = currentIndex - 1;

                    // Navigation flags for Common area
                    isLastPage = false;
                    nextActionAvailable = true;
                    previousActionAvailable = prevIndex > 0;
                }
                // Navigating within the Group or jumping back to Common
                else
                {
                    var groupPages = this.Pages
                        .Where(wizardPage => wizardPage.Group is not null)
                        .Where(wizardPage => ReferenceEquals(wizardPage.Group, wizardControl.ActiveGroup));

                    var firstPageGroupIndex = this.Pages.IndexOf(groupPages.First());

                    // If we are at the first page of the group, jump back to the last Common page
                    if (currentIndex == firstPageGroupIndex)
                        prevIndex = lastCommonPageIndex;
                    // Otherwise, just move to the previous page in the sequence
                    else
                        prevIndex = currentIndex - 1;

                    // After moving back, we are definitely not on the last page of the group anymore
                    isLastPage = false;
                    nextActionAvailable = true;
                    previousActionAvailable = prevIndex >= 0;
                }

                //// Standard safety and event triggering logic
                if (prevIndex < 0)
                    throw new Exception("Invalid Navigation, Could not determine the previous page index.");

                // Perform the actual selection change
                this.SelectedIndex = prevIndex;

                // Synchronize UI properties
                this.IsLastPage = isLastPage;
                this.IsNextActionAvailable = nextActionAvailable;
                this.IsPreviousActionAvailable = previousActionAvailable;

                // Refresh the view
                wizardControl.InternalPageChangedObs.OnNext(Unit.Default);

            }

        }

    }
}
