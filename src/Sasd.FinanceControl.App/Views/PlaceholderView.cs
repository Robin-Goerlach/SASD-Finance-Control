using Sasd.FinanceControl.App.Presentation;

namespace Sasd.FinanceControl.App.Views;

/// <summary>
/// Makes deliberately deferred modules visible without pretending that their
/// domain behavior already exists.
/// </summary>
public sealed class PlaceholderView : UserControl
{
    /// <summary>Initializes the placeholder for a roadmap page.</summary>
    public PlaceholderView(PageDescriptor page)
    {
        ArgumentNullException.ThrowIfNull(page);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            Padding = new Padding(8),
        };

        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            Text = page.Title,
            Margin = new Padding(0, 0, 0, 10),
        });

        layout.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(850, 0),
            Text = page.Description,
            Margin = new Padding(0, 0, 0, 10),
        });

        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Text = $"Geplant: {page.RoadmapPhase}",
            Margin = new Padding(0, 0, 0, 10),
        });

        layout.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(850, 0),
            Text = "Dieses Modul ist im aktuellen Milestone bewusst noch nicht implementiert. " +
                   "Der Navigationspunkt bleibt stabil, bis die zugehörige Fachdomäne umgesetzt wird.",
        });

        Controls.Add(layout);
    }
}
