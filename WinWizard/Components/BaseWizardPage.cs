using Microsoft.DotNet.DesignTools.Designers;
using System.ComponentModel;
using System.Drawing.Drawing2D;
using WinWizard.Implementations;

namespace WinWizard.Components
{
    /// <summary>
    /// Represents a specialized page container within the wizard.
    /// Features a hand-painted header area with support for titles, subtitles, and icons.
    /// </summary>
    [ToolboxItem(false)]                      // Hidden from toolbox; pages should be managed via the Wizard's designer
    [Designer(typeof(ParentControlDesigner))] // Allows dropping child controls onto the page area
    public class BaseWizardPage : Control, IComponent
    {

        private BaseWizardGroup? _group = null;

        /// <summary>
        /// The fixed height of the header area in pixels.
        /// </summary>
        private const int HEADER_HEIGHT = 64;

        /// <summary>
        /// Bold font used for the primary page title.
        /// </summary>
        private readonly Font _titleFont = new("Verdana", 10, FontStyle.Bold);

        /// <summary>
        /// Regular font used for the secondary page description.
        /// </summary>
        private readonly Font _subtitleFont = new Font("Verdana", 8);

        /// <summary>
        /// Backing field for the header background color.
        /// </summary>
        private Color _headerBackColor = SystemColors.ControlLightLight;

        /// <summary>
        /// Backing field for the main title text color.
        /// </summary>
        private Color _titleForeColor = SystemColors.ControlText;

        /// <summary>
        /// Backing field for the subtitle text color.
        /// </summary>
        private Color _subTitleForeColor = SystemColors.ControlText;

        /// <summary>
        /// Backing field for the horizontal separator line color.
        /// </summary>
        private Color _separatorColor = Color.LightGray;

        /// <summary>
        /// Backing field for the header icon/image.
        /// </summary>
        private Image? _image;

        /// <summary>
        /// Backing field for the header title string.
        /// </summary>
        private string _title = "Page title";

        /// <summary>
        /// Backing field for the header subtitle string.
        /// </summary>
        private string _subTitle = "Page sub title";

        /// <summary>
        /// Initializes a new instance of the <see cref="BaseWizardPage"/> class.
        /// Sets default layout styles for seamless integration into the wizard container.
        /// </summary>
        public BaseWizardPage() : base()
        {
            // Forces the page to occupy the entire available space provided by the wizard
            this.Dock = DockStyle.Fill;

            // Reduces flickering by using a secondary buffer for all GDI+ painting operations
            this.DoubleBuffered = true;

            // Informs the engine that this control acts as a container for other controls
            this.SetStyle(ControlStyles.ContainerControl, true);
        }

        /// <summary>
        /// Defines the usable interior area of the page.
        /// Offsets the vertical start point to reserve the top region for the custom header.
        /// </summary>
        public override Rectangle DisplayRectangle
        {

            get
            {
                var clientRect = base.ClientRectangle;
                clientRect.Y += HEADER_HEIGHT;
                clientRect.Height -= HEADER_HEIGHT;
                return clientRect;
            }

        }
        /// <summary>
        /// Gets or sets the foreground color of the primary title text.
        /// </summary>
        [Category("Appearance")]
        [Description("The color of the title text.")]
        public Color TitleForeColor
        {
            get => _titleForeColor;
            set
            {
                if (value != _titleForeColor)
                {
                    _titleForeColor = value;
                    this.Invalidate();
                }
            }
        }

        /// <summary>
        /// Gets or sets the foreground color of the subtitle text.
        /// </summary>
        [Category("Appearance")]
        [Description("The color of the subtitle text.")]
        public Color SubTitleForeColor
        {
            get => _subTitleForeColor;
            set
            {
                if (_subTitleForeColor != value)
                {
                    _subTitleForeColor = value;
                    this.Invalidate();
                }
            }
        }


        /// <summary>
        /// Gets or sets the background color of the header area.
        /// </summary>
        [Category("Appearance")]
        [Description("The background color used specifically for the top header section.")]
        public Color HeaderBackColor
        {
            get => _headerBackColor;
            set
            {
                if (_headerBackColor != value)
                {
                    _headerBackColor = value;
                    this.Invalidate();
                }
            }
        }

        /// <summary>
        /// Gets or sets the color of the separator line at the bottom of the header.
        /// </summary>
        [Category("Appearance")]
        [Description("The color of the separator line at the bottom of the header.")]
        public Color SeparatorColor
        {
            get => _separatorColor;
            set
            {
                if (value != _separatorColor)
                {
                    _separatorColor = value;
                    this.Invalidate();
                }
            }
        }


        /// <summary>
        /// Gets or sets the icon displayed on the left side of the header.
        /// </summary>
        [Category("Appearance")]
        [DefaultValue(null)]
        [Description("The icon displayed on the left side of the header.")]
        public Image? Image
        {
            get => _image;
            set
            {
                if (!ReferenceEquals(_image, value))
                {
                    _image = value;
                    this.Invalidate();
                }
            }
        }

        /// <summary>
        /// Gets or sets the primary title text displayed in the header.
        /// </summary>
        [Category("Appearance")]
        [Description("The primary title displayed in the header.")]
        public string Title
        {
            get => _title;
            set
            {
                if (_title != value)
                {
                    _title = value;
                    this.Invalidate();
                }
            }
        }

        /// <summary>
        /// Gets or sets the secondary description text displayed below the title.
        /// </summary>
        [Category("Appearance")]
        [Description("The secondary description displayed below the title.")]
        public string SubTitle
        {
            get => _subTitle;
            set
            {
                if (_subTitle != value)
                {
                    _subTitle = value;
                    this.Invalidate();
                }
            }
        }

        [Category("Appearance")]
        [DisplayName("Target Group")]
        [TypeConverter(typeof(BaseGroupPageConverter))]
        public BaseWizardGroup? Group
        {
            get => _group;
            set
            {
                if (!ReferenceEquals(Group, value))
                {
                    _group = value;
                }
            }
        }


        /// <summary>
        /// Executes custom painting for the header area.
        /// Renders background, images, and text with precise positioning.
        /// </summary>
        /// <param name="e">A <see cref="PaintEventArgs"/> containing the event data.</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            // Safety check for disposed objects
            if (this.IsDisposed || this.Disposing)
                return;

            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Drawing constants for layout spacing
            const int margin = 6;
            const int spacingAfterIcon = 2;
            const int subtitleSpacing = 2;

            int xAnchorPoint = margin;
            int yAnchorPoint = 14;

            Rectangle currentRect = this.ClientRectangle;

            // Render the header background color
            using (Brush headerBrush = new SolidBrush(HeaderBackColor))
                g.FillRectangle(headerBrush, 0, 0, currentRect.Width, HEADER_HEIGHT);

            // Render the page icon (if provided) centered vertically
            if (this.Image is not null)
            {
                int imageY = (HEADER_HEIGHT - this.Image.Height) / 2;
                g.DrawImage(this.Image, margin, imageY);

                // Shift text to the right to accommodate the icon
                xAnchorPoint = margin + this.Image.Width + spacingAfterIcon;
            }

            // Render the Title text
            TextRenderer.DrawText(
                g,
                this.Title,
                _titleFont,
                new Point(xAnchorPoint, yAnchorPoint),
                _titleForeColor
            );

            // Calculate the vertical offset for the subtitle based on title height
            yAnchorPoint += _titleFont.Height + subtitleSpacing;

            // Render the Subtitle text
            TextRenderer.DrawText(
                g,
                this.SubTitle,
                _subtitleFont,
                new Point(xAnchorPoint, yAnchorPoint),
                _subTitleForeColor
            );

            // Render the horizontal separator line at the bottom of the header
            using Pen spreatorPen = new(_separatorColor, 0.5f);
            g.DrawLine(spreatorPen, currentRect.X, HEADER_HEIGHT, currentRect.Width, HEADER_HEIGHT);

        }
    }
}
