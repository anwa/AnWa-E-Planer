using System.Globalization;
using System.Printing;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;
using AnWaEPlaner.Core.Services;
using AnWaEPlaner.Services;
using AnWaEPlaner.ViewModels;

using AnWaSoft.Design.Wpf.Controls;
using AnWaSoft.Design.Wpf.Status;

using MaterialDesignThemes.Wpf;

using Microsoft.Win32;

namespace AnWaEPlaner.Windows;

/// <summary>
/// The single-line diagram of every circuit, shown, printed or saved as SVG, and the editor of its wiring: junction
/// boxes, cable sections with cable type, conductors and length, and the positions of boxes and devices.
/// </summary>
public partial class CircuitDiagramWindow : ChromeWindow
{
    private const double PageMargin = 48;
    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    private readonly BoardViewModel _board;

    private DiagramDrawing? _drawing;
    private CircuitDiagram? _diagram;

    // Editor state: the automatic wiring as a draft until the first change, the selection and a running drag.
    private CircuitWiring? _draft;
    private string? _selectedNode;
    private string? _selectedSection;
    private string? _connectFrom;
    private (string NodeId, double DX, double DY, bool Moved)? _drag;
    private (string SectionId, bool Moved)? _labelDrag;

    public CircuitDiagramWindow(BoardViewModel board, ISettingsService settings, CircuitViewModel? selected)
    {
        _board = board;
        InitializeComponent();
        PaneLayout.Attach(this, settings, "Diagram", ListColumn, SheetColumn);
        SectionCable.ItemsSource = board.CableTypes;
        CircuitList.ItemsSource = board.Circuits;
        CircuitList.SelectedItem = selected ?? board.Circuits.FirstOrDefault();
        CircuitList.ScrollIntoView(CircuitList.SelectedItem);
    }

    private CircuitViewModel? Current => CircuitList.SelectedItem as CircuitViewModel;

    private bool Editing => EditToggle.IsChecked == true;

    /// <summary>The wiring the editor works on: the planned one, or the automatic one as a draft.</summary>
    private CircuitWiring? EditWiring => Current is { } circuit ? circuit.Model.Wiring ?? _draft : null;

    private DiagramDrawing DrawingOf(CircuitViewModel circuit) => DiagramDrawing.Of(_board.DiagramOf(circuit.Model), DateTime.Now);

    private void OnCircuitSelected(object sender, SelectionChangedEventArgs e)
    {
        ClearSelection();
        PrepareEditing();
        Redraw();
        SheetScroll.ScrollToTop();
    }

    // ---- Drawing -------------------------------------------------------------------------------------------------

    private void Redraw()
    {
        if (Current is not { } circuit)
        {
            Sheet.Drawing = _drawing = null;
            _diagram = null;
            HintText.Text = string.Empty;
            return;
        }

        _diagram = _board.DiagramOf(circuit.Model);
        if (Editing && EditWiring is { } wiring)
        {
            _diagram = _diagram with { Wiring = wiring };
            _drawing = DiagramDrawing.Of(_diagram, DateTime.Now, new DiagramSelection(_selectedNode, _selectedSection, _connectFrom));
        }
        else
        {
            _drawing = DiagramDrawing.Of(_diagram, DateTime.Now);
        }

        Sheet.Drawing = _drawing;
        UpdateHint();
        UpdateProperties();
    }

    private void UpdateHint()
    {
        if (!Editing)
        {
            HintText.Text = Current?.Model.Wiring is null
                ? "Der Plan entsteht aus der Zuordnung der Geräte zu den Stromkreisen: eine Abzweigdose je Raum, die Geräte des Raums dahinter. Mit „Verdrahtung bearbeiten“ planst du Abzweigdosen, Leitungen, Aderzahlen und Längen selbst."
                : "Der Plan zeigt die geplante Verdrahtung. Mit „Verdrahtung bearbeiten“ änderst du sie.";
            return;
        }

        int open = EditWiring?.Nodes.Count(n => n.Kind == WiringNodeKind.Point && !EditWiring.IsConnected(n.Id)) ?? 0;
        string tool = BoxTool.IsChecked == true
            ? "Klicke in den Plan, um eine Abzweigdose zu setzen."
            : ConnectTool.IsChecked == true
                ? _connectFrom is null ? "Klicke den Anfang der Leitung an: Einspeisung, Abzweigdose oder Gerät." : "Klicke jetzt das Ende der Leitung an."
                : "Ziehe Abzweigdosen und Geräte mit der Maus; klicke eine Leitung an, um Kabeltyp, Adern und Länge einzutragen.";
        HintText.Text = open > 0 ? $"{tool} {open} Gerät(e) sind noch nicht angeschlossen." : tool;
    }

    // ---- Editing ------------------------------------------------------------------------------------------------

    private void OnEditChanged(object sender, RoutedEventArgs e)
    {
        Tools.Visibility = Editing ? Visibility.Visible : Visibility.Collapsed;
        PropertiesCard.Visibility = Editing ? Visibility.Visible : Visibility.Collapsed;
        ClearSelection();
        PrepareEditing();
        Redraw();
    }

    /// <summary>
    /// Before editing a circuit: a planned wiring takes in the devices assigned since it was drawn (as unconnected
    /// points); without a planned wiring the automatic one is the draft that becomes the plan with the first change.
    /// </summary>
    private void PrepareEditing()
    {
        _draft = null;
        if (!Editing || Current is not { } circuit)
        {
            return;
        }

        CircuitDiagram diagram = _board.DiagramOf(circuit.Model);
        if (circuit.Model.Wiring is null)
        {
            _draft = WiringLayout.Default(diagram);
        }
        else if (diagram.Wiring is { } synced && (synced.Nodes.Count != circuit.Model.Wiring.Nodes.Count || synced.Sections.Count != circuit.Model.Wiring.Sections.Count))
        {
            circuit.Model.Wiring = synced;
            circuit.WiringChanged();
        }
    }

    /// <summary>The wiring to change; the draft becomes the planned wiring of the circuit.</summary>
    private CircuitWiring Modify()
    {
        CircuitViewModel circuit = Current!;
        if (circuit.Model.Wiring is null)
        {
            circuit.Model.Wiring = _draft ?? WiringLayout.Default(_board.DiagramOf(circuit.Model));
            _draft = null;
        }

        return circuit.Model.Wiring;
    }

    private void Changed()
    {
        Current?.WiringChanged();
        Redraw();
    }

    private void ClearSelection()
    {
        _selectedNode = null;
        _selectedSection = null;
        _connectFrom = null;
        _drag = null;
        _labelDrag = null;
    }

    /// <summary>Exactly one tool is active: checking one unchecks the others.</summary>
    private void OnToolChecked(object sender, RoutedEventArgs e)
    {
        if (SelectTool is null || BoxTool is null || ConnectTool is null)
        {
            return; // during InitializeComponent
        }

        foreach (ToggleButton tool in new[] { SelectTool, BoxTool, ConnectTool }.Where(t => t != sender))
        {
            tool.IsChecked = false;
        }

        _connectFrom = null;
        Redraw();
    }

    /// <summary>Unchecking the active tool goes back to selecting.</summary>
    private void OnToolUnchecked(object sender, RoutedEventArgs e)
    {
        if (SelectTool is not null && BoxTool is not null && ConnectTool is not null
            && SelectTool.IsChecked != true && BoxTool.IsChecked != true && ConnectTool.IsChecked != true)
        {
            SelectTool.IsChecked = true;
        }
    }

    private void OnSheetMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!Editing || _drawing is null || EditWiring is not { } wiring)
        {
            return;
        }

        Point position = e.GetPosition(Sheet);
        DiagramHit? hit = _drawing.HitTest(position.X, position.Y);
        WiringNode? node = hit is { IsSection: false } ? wiring.Find(hit.Id) : null;

        if (BoxTool.IsChecked == true)
        {
            CircuitWiring changed = Modify();
            var box = new WiringNode
            {
                Kind = WiringNodeKind.JunctionBox,
                Label = $"AD {NextBoxNumber(changed)}",
                X = WiringLayout.Snap(position.X),
                Y = WiringLayout.Snap(position.Y),
            };
            changed.Nodes.Add(box);
            SelectNode(box.Id);
            Changed();
            return;
        }

        if (ConnectTool.IsChecked == true)
        {
            if (node is null)
            {
                _connectFrom = null;
            }
            else if (_connectFrom is null)
            {
                _connectFrom = node.Id;
            }
            else
            {
                string from = _connectFrom;
                _connectFrom = null;
                if (Modify().Connect(from, node.Id) is { } section)
                {
                    SelectSection(section.Id);
                    Changed();
                    return;
                }
            }

            Redraw();
            return;
        }

        if (node is not null)
        {
            SelectNode(node.Id);
            if (node.Kind != WiringNodeKind.Feed)
            {
                _drag = (node.Id, position.X - node.X, position.Y - node.Y, false);
                Sheet.CaptureMouse();
            }
        }
        else if (hit is { IsLabel: true })
        {
            // The conductor strokes and the cable text are dragged along their cable.
            SelectSection(hit.Id);
            _labelDrag = (hit.Id, false);
            Sheet.CaptureMouse();
        }
        else if (hit is { IsSection: true })
        {
            SelectSection(hit.Id);
        }
        else
        {
            ClearSelection();
        }

        Redraw();
    }

    /// <summary>The number after the highest "AD n" label of the wiring.</summary>
    private static int NextBoxNumber(CircuitWiring wiring)
        => wiring.Nodes
            .Select(n => n.Label.StartsWith("AD ", StringComparison.Ordinal) && int.TryParse(n.Label.AsSpan(3), out int number) ? number : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;

    private void OnSheetMouseMove(object sender, MouseEventArgs e)
    {
        if (_labelDrag is { } labelDrag && e.LeftButton == MouseButtonState.Pressed && _drawing is not null)
        {
            Point at = e.GetPosition(Sheet);
            if (_drawing.PositionOnSection(labelDrag.SectionId, at.X, at.Y) is { } along
                && Modify().Sections.FirstOrDefault(s => s.Id == labelDrag.SectionId) is { } dragged
                && dragged.LabelAt != along)
            {
                dragged.LabelAt = along;
                _labelDrag = labelDrag with { Moved = true };
                Redraw();
            }

            return;
        }

        if (_drag is not { } drag || e.LeftButton != MouseButtonState.Pressed || EditWiring?.Find(drag.NodeId) is not { } node)
        {
            return;
        }

        Point position = e.GetPosition(Sheet);
        // The whole sheet below the title can be used, also beside the board above the first box.
        double x = WiringLayout.Snap(Math.Max(position.X - drag.DX, 20));
        double y = WiringLayout.Snap(Math.Max(position.Y - drag.DY, 80));
        if (x != node.X || y != node.Y)
        {
            // The first move turns the draft into the planned wiring; the node is the same object there.
            WiringNode target = Modify().Find(drag.NodeId) ?? node;
            target.X = x;
            target.Y = y;
            _drag = drag with { Moved = true };
            Redraw();
        }
    }

    private void OnSheetMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_labelDrag is { } labelDrag)
        {
            _labelDrag = null;
            Sheet.ReleaseMouseCapture();
            if (labelDrag.Moved)
            {
                Changed();
            }

            return;
        }

        if (_drag is { } drag)
        {
            _drag = null;
            Sheet.ReleaseMouseCapture();
            if (drag.Moved)
            {
                Changed();
            }
        }
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (Editing && e.Key == Key.Delete && Keyboard.FocusedElement is not TextBox && Keyboard.FocusedElement is not ComboBox)
        {
            DeleteSelection();
            e.Handled = true;
        }
        else if (Editing && e.Key == Key.Escape && _connectFrom is not null)
        {
            _connectFrom = null;
            Redraw();
            e.Handled = true;
        }
    }

    private void OnDeleteClick(object sender, RoutedEventArgs e) => DeleteSelection();

    private void DeleteSelection()
    {
        if (EditWiring is not { } wiring)
        {
            return;
        }

        if (_selectedSection is { } sectionId)
        {
            Modify().Sections.RemoveAll(s => s.Id == sectionId);
        }
        else if (_selectedNode is { } nodeId && wiring.Find(nodeId) is { Kind: WiringNodeKind.JunctionBox })
        {
            Modify().Remove(nodeId);
        }
        else
        {
            return;
        }

        ClearSelection();
        Changed();
    }

    private void OnResetClick(object sender, RoutedEventArgs e)
    {
        if (Current is not { } circuit || circuit.Model.Wiring is null)
        {
            return;
        }

        if (MessageDialog.Confirm(this, $"Die geplante Verdrahtung von „{circuit.Model.Label}“ verwerfen? Abzweigdosen, Leitungen und Längen gehen verloren; der Plan wird wieder automatisch angeordnet.",
                Title, "Verwerfen", "Abbrechen", StatusKind.Warning))
        {
            circuit.Model.Wiring = null;
            ClearSelection();
            PrepareEditing();
            Changed();
        }
    }

    // ---- Properties ---------------------------------------------------------------------------------------------

    private void SelectNode(string id)
    {
        _selectedNode = id;
        _selectedSection = null;
    }

    private void SelectSection(string id)
    {
        _selectedSection = id;
        _selectedNode = null;
    }

    private void UpdateProperties()
    {
        SectionPanel.Visibility = Visibility.Collapsed;
        BoxPanel.Visibility = Visibility.Collapsed;
        HeightPanel.Visibility = Visibility.Collapsed;
        SwitchPanel.Children.Clear();
        SelectionHint.Text = string.Empty;
        if (!Editing || EditWiring is not { } wiring)
        {
            return;
        }

        if (_selectedSection is { } sectionId && wiring.Sections.FirstOrDefault(s => s.Id == sectionId) is { } section)
        {
            SelectionTitle.Text = $"Leitung {NameOf(wiring.Find(section.FromId))} – {NameOf(wiring.Find(section.ToId))}";
            SectionPanel.Visibility = Visibility.Visible;
            SectionCable.Text = section.CableType ?? string.Empty;
            SectionConductors.Text = section.Conductors?.ToString(s_german) ?? string.Empty;
            SectionLength.Text = section.LengthM?.ToString("0.##", s_german) ?? string.Empty;
            SectionExit.SelectedIndex = (int)section.EffectiveExit;
            SelectionHint.Text = "Ohne Kabeltyp gilt der Kabeltyp des Stromkreises. Sobald Leitungen Längen haben, ist die Kabellänge des Stromkreises ihre Summe je Kabeltyp. Aderzahl und Beschriftung kannst du mit der Maus entlang der Leitung ziehen.";
            return;
        }

        WiringNode? node = wiring.Find(_selectedNode);
        switch (node?.Kind)
        {
            case WiringNodeKind.JunctionBox:
                SelectionTitle.Text = "Abzweigdose";
                BoxPanel.Visibility = Visibility.Visible;
                BoxLabel.Text = node.Label;
                ShowHeight(node);
                SelectionHint.Text = "Entf löscht die Dose mit ihren Leitungen. Abzweigdosen zählen für die Materialliste.";
                break;
            case WiringNodeKind.Feed:
                SelectionTitle.Text = "Einspeisung";
                SelectionHint.Text = "Hier verlässt die Leitung des Stromkreises den Verteiler. Verbinde sie mit der ersten Abzweigdose oder einem Gerät.";
                break;
            case WiringNodeKind.Point when _diagram?.Points.FirstOrDefault(p => p.Key == node.PointKey) is { } point:
                SelectionTitle.Text = $"{point.Label} · {point.Room}";
                ShowHeight(node);
                SelectionHint.Text = point.Detail ?? string.Empty;
                foreach ((Field field, int index) in (point.UniversalSwitches ?? []).Select((f, i) => (f, i)))
                {
                    SwitchPanel.Children.Add(SwitchUseBox(field, point.UniversalSwitches!.Count > 1 ? $"Schalter {index + 1}: Verwendung" : "Verwendung des Schalters"));
                }

                break;
            default:
                SelectionTitle.Text = "Nichts ausgewählt";
                SelectionHint.Text = "Klicke eine Abzweigdose, ein Gerät oder eine Leitung an.";
                break;
        }
    }

    private void ShowHeight(WiringNode node)
    {
        HeightPanel.Visibility = Visibility.Visible;
        NodeHeight.Text = node.HeightCm?.ToString(s_german) ?? string.Empty;
    }

    private void OnHeightChanged(object sender, RoutedEventArgs e)
    {
        if (EditWiring?.Find(_selectedNode) is not { Kind: not WiringNodeKind.Feed } shown)
        {
            return;
        }

        int? height = int.TryParse(NodeHeight.Text.Replace("cm", string.Empty, StringComparison.Ordinal).Trim(), NumberStyles.Integer, s_german, out int h) && h > 0 ? h : null;
        if (height == shown.HeightCm)
        {
            return;
        }

        Modify().Find(shown.Id)!.HeightCm = height;
        Changed();
    }

    /// <summary>The exit at the junction box: the items of the selection follow the order of <see cref="BoxExit"/>.</summary>
    private void OnExitChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SectionExit.SelectedIndex < 0 || EditWiring?.Sections.FirstOrDefault(s => s.Id == _selectedSection) is not { } shown
            || shown.EffectiveExit == (BoxExit)SectionExit.SelectedIndex)
        {
            return;
        }

        WiringSection section = Modify().Sections.First(s => s.Id == shown.Id);
        section.Exit = (BoxExit)SectionExit.SelectedIndex;
        section.StraightExit = false;
        Changed();
    }

    /// <summary>A selection for the use of a universal switch insert: off or two-way switch.</summary>
    private ComboBox SwitchUseBox(Field field, string hint)
    {
        var box = new ComboBox
        {
            ItemsSource = new[] { "Ausschalter", "Wechselschalter" },
            SelectedIndex = field.SwitchUse == SwitchKind.TwoWay ? 1 : 0,
            Margin = new Thickness(0, 0, 0, 12),
            Style = (Style)FindResource("MaterialDesignFloatingHintComboBox"),
        };
        HintAssist.SetHint(box, hint);
        System.Windows.Automation.AutomationProperties.SetName(box, hint);
        box.SelectionChanged += (_, _) =>
        {
            SwitchKind use = box.SelectedIndex == 1 ? SwitchKind.TwoWay : SwitchKind.Off;
            if (field.SwitchUse != use)
            {
                field.SwitchUse = use;
                Changed();
            }
        };
        return box;
    }

    private string NameOf(WiringNode? node) => node?.Kind switch
    {
        WiringNodeKind.Feed => "Verteiler",
        WiringNodeKind.JunctionBox => string.IsNullOrWhiteSpace(node.Label) ? "Abzweigdose" : node.Label,
        WiringNodeKind.Point => _diagram?.Points.FirstOrDefault(p => p.Key == node.PointKey)?.Label ?? "Gerät",
        _ => "?",
    };

    private void OnFieldKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            if (sender == BoxLabel)
            {
                OnBoxChanged(sender, e);
            }
            else if (sender == NodeHeight)
            {
                OnHeightChanged(sender, e);
            }
            else
            {
                OnSectionChanged(sender, e);
            }

            e.Handled = true;
        }
    }

    private void OnSectionChanged(object sender, RoutedEventArgs e)
    {
        if (EditWiring?.Sections.FirstOrDefault(s => s.Id == _selectedSection) is not { } shown)
        {
            return;
        }

        string? cable = string.IsNullOrWhiteSpace(SectionCable.Text) ? null : SectionCable.Text.Trim();
        int? conductors = int.TryParse(SectionConductors.Text.Trim(), NumberStyles.Integer, s_german, out int c) && c > 0 ? c : null;
        decimal? length = decimal.TryParse(SectionLength.Text.Replace("m", string.Empty, StringComparison.Ordinal).Trim(), NumberStyles.Number, s_german, out decimal l) && l > 0
            ? Math.Round(l, 2)
            : null;
        if (cable == shown.CableType && conductors == shown.Conductors && length == shown.LengthM)
        {
            return;
        }

        WiringSection section = Modify().Sections.First(s => s.Id == shown.Id);
        section.CableType = cable;
        section.Conductors = conductors;
        section.LengthM = length;
        Changed();
    }

    private void OnBoxChanged(object sender, RoutedEventArgs e)
    {
        if (EditWiring?.Find(_selectedNode) is not { Kind: WiringNodeKind.JunctionBox } shown || shown.Label == BoxLabel.Text.Trim())
        {
            return;
        }

        Modify().Find(shown.Id)!.Label = BoxLabel.Text.Trim();
        Changed();
    }

    // ---- Output -------------------------------------------------------------------------------------------------

    private void OnSvgClick(object sender, RoutedEventArgs e)
    {
        if (Current is not { } circuit)
        {
            MessageDialog.Show(this, "Es gibt noch keinen Stromkreis.", Title, StatusKind.Neutral);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Übersichtsschaltplan speichern",
            Filter = "SVG-Grafik (*.svg)|*.svg",
            FileName = FileName($"Übersichtsschaltplan {circuit.Model.Label}") + ".svg",
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            File.WriteAllText(dialog.FileName, DrawingOf(circuit).ToSvg(), new UTF8Encoding(false));
            MessageDialog.Show(this, $"Gespeichert:\n{dialog.FileName}", Title, StatusKind.Ok);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageDialog.Show(this, $"Das Speichern ist fehlgeschlagen:\n{ex.Message}", Title, StatusKind.Error);
        }
    }

    private void OnPrintClick(object sender, RoutedEventArgs e)
    {
        List<CircuitViewModel> circuits = PrintAll.IsChecked == true ? [.. _board.Circuits] : Current is { } current ? [current] : [];
        if (circuits.Count == 0)
        {
            MessageDialog.Show(this, "Es gibt noch keinen Stromkreis.", Title, StatusKind.Neutral);
            return;
        }

        var dialog = new PrintDialog();
        dialog.PrintTicket.PageOrientation = PageOrientation.Landscape;
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        double width = dialog.PrintableAreaWidth;
        double height = dialog.PrintableAreaHeight;
        var document = new FixedDocument();
        document.DocumentPaginator.PageSize = new Size(width, height);
        foreach (CircuitViewModel circuit in circuits)
        {
            var page = new FixedPage { Width = width, Height = height };
            var sheet = new Viewbox
            {
                Width = width - (2 * PageMargin),
                Height = height - (2 * PageMargin),
                Stretch = System.Windows.Media.Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Top,
                Child = new DiagramView { Drawing = DrawingOf(circuit) },
            };
            FixedPage.SetLeft(sheet, PageMargin);
            FixedPage.SetTop(sheet, PageMargin);
            page.Children.Add(sheet);
            page.Measure(new Size(width, height));
            page.Arrange(new Rect(0, 0, width, height));
            document.Pages.Add(new PageContent { Child = page });
        }

        dialog.PrintDocument(document.DocumentPaginator, circuits.Count == 1 ? $"Übersichtsschaltplan {circuits[0].Model.Label}" : "Übersichtsschaltpläne");
    }

    private static string FileName(string text)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        return new string([.. text.Select(c => invalid.Contains(c) ? '_' : c)]).Trim();
    }
}
