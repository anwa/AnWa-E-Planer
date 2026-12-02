using System.Collections.ObjectModel;
using System.Globalization;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;

namespace AnWaEPlaner.ViewModels;

/// <summary>A circuit in a selection list; <see cref="Id"/> null stands for "not assigned".</summary>
public sealed record CircuitOption(string? Id, string Name);

/// <summary>
/// The distribution board of the project: enclosure, RCDs and circuits, with the board check. Every change is written
/// into the <see cref="Board"/> model at once and reported through <see cref="Changed"/>.
/// </summary>
public sealed class BoardViewModel : ObservableObject
{
    private readonly Project _project;
    private readonly ICatalogStore _catalog;
    private readonly ICableTableStore _cables;
    private BoardResult _result = new([], 0, null, 0);

    public BoardViewModel(Project project, ICatalogStore catalog, ICableTableStore cables)
    {
        _project = project;
        _catalog = catalog;
        _cables = cables;
        Reload();
    }

    public event EventHandler? Changed;

    /// <summary>
    /// A designation or an RCD assignment changed; the window calls <see cref="Arrange"/> once the edit is committed,
    /// so that rows do not move while they are edited.
    /// </summary>
    public event EventHandler? ArrangeRequested;

    /// <summary>Group of the circuits without RCD.</summary>
    public NoRcdGroup NoRcd { get; } = new();

    public Board Board => _project.Board;

    public IReadOnlyList<Article> Enclosures { get; private set; } = [];

    public IReadOnlyList<Article> RcdArticles { get; private set; } = [];

    public IReadOnlyList<Article> Breakers { get; private set; } = [];

    public IReadOnlyList<string> CableTypes { get; private set; } = [];

    public ObservableCollection<RcdViewModel> Rcds { get; } = [];

    public ObservableCollection<CircuitViewModel> Circuits { get; } = [];

    /// <summary>RCDs for the circuit list, with "none" first.</summary>
    public ObservableCollection<CircuitRcdOption> RcdOptions { get; } = [new CircuitRcdOption(null, "kein FI")];

    public Article? Enclosure
    {
        get => _catalog.Find(Board.EnclosureArticleNumber);
        set
        {
            if (value is not null && value.ArticleNumber != Board.EnclosureArticleNumber)
            {
                Board.EnclosureArticleNumber = value.ArticleNumber;
                OnPropertyChanged();
                Update();
            }
        }
    }

    public string UsageText => _result.AvailableModules is { } available
        ? $"Belegt: {_result.UsedModules} von {available} TE"
        : $"Belegt: {_result.UsedModules} TE";

    public CheckState State => _result.State;

    public string StateText => _result.State switch
    {
        CheckState.Ok => "Vollständig",
        CheckState.Warning => "Prüfen",
        _ => "Fehler",
    };

    /// <summary>Findings of the board that do not belong to one circuit.</summary>
    public IReadOnlyList<BoardIssue> BoardIssues => [.. _result.Issues.Where(i => i.CircuitId is null)];

    public string CableTableHint => _cables.Table.Confirmed
        ? "Kabeltabelle bestätigt."
        : "Die Kabeltabelle ist nicht bestätigt: trage je Kabeltyp den höchsten LS-Nennstrom für deine Verlegeart ein.";

    public void Reload()
    {
        Enclosures = [.. _catalog.Articles.Where(a => a.Kind == ArticleKind.Enclosure)];
        RcdArticles = [.. _catalog.Articles.Where(a => a.Kind == ArticleKind.Rcd)];
        Breakers = [.. _catalog.Articles.Where(a => a.Kind == ArticleKind.Mcb).OrderBy(a => a.Poles).ThenBy(a => a.Characteristic).ThenBy(a => a.RatedCurrentA)];
        CableTypes = _cables.Table.CableTypes;
        OnPropertyChanged(nameof(Enclosures));
        OnPropertyChanged(nameof(RcdArticles));
        OnPropertyChanged(nameof(Breakers));
        OnPropertyChanged(nameof(CableTypes));
        OnPropertyChanged(nameof(Enclosure));
        OnPropertyChanged(nameof(CableTableHint));
        Rcds.Clear();
        foreach (RcdSlot rcd in Board.Rcds)
        {
            Rcds.Add(new RcdViewModel(rcd, this));
        }

        Circuits.Clear();
        foreach (Circuit circuit in Board.Circuits)
        {
            Circuits.Add(new CircuitViewModel(circuit, this));
        }

        RcdOptions.Clear();
        RcdOptions.Add(new CircuitRcdOption(null, "kein FI"));
        RefreshRcdOptions();
        Recheck();
    }

    public void AddRcd()
    {
        var rcd = new RcdSlot
        {
            Name = Designation.Next(Board.Rcds.Select(r => r.Name), "FI "),
            ArticleNumber = RcdArticles.FirstOrDefault(a => a.Type == "CDA440D")?.ArticleNumber ?? RcdArticles.FirstOrDefault()?.ArticleNumber,
        };
        Board.Rcds.Add(rcd);
        Rcds.Add(new RcdViewModel(rcd, this));
        RefreshRcdOptions();
        Update();
        RequestArrange();
    }

    public void RemoveRcd(RcdViewModel rcd)
    {
        Board.Rcds.Remove(rcd.Model);
        Rcds.Remove(rcd);
        foreach (Circuit circuit in Board.Circuits.Where(c => c.RcdId == rcd.Model.Id))
        {
            circuit.RcdId = null;
        }

        RefreshRcdOptions();
        foreach (CircuitViewModel circuit in Circuits)
        {
            circuit.RcdChanged();
        }

        Update();
        RequestArrange();
    }

    public void AddCircuit()
    {
        var circuit = new Circuit
        {
            Designation = Designation.Next(Board.Circuits.Select(c => c.Designation), "LS "),
            Name = $"Stromkreis {Board.Circuits.Count + 1}",
            RcdId = Board.Rcds.FirstOrDefault()?.Id,
            BreakerArticleNumber = Breakers.FirstOrDefault(a => a.Type == "MBN116")?.ArticleNumber,
        };
        Board.Circuits.Add(circuit);
        Circuits.Add(new CircuitViewModel(circuit, this));
        Update();
        RequestArrange();
    }

    public void RemoveCircuit(CircuitViewModel circuit)
    {
        Board.Circuits.Remove(circuit.Model);
        Circuits.Remove(circuit);

        // Devices and equipment of the circuit are no longer assigned.
        foreach (Room room in _project.Rooms)
        {
            foreach (Field field in room.Combinations.SelectMany(c => c.Fields).Where(f => f.CircuitId == circuit.Model.Id))
            {
                field.CircuitId = null;
            }

            foreach (EquipmentItem item in room.Equipment.Where(e => e.CircuitId == circuit.Model.Id))
            {
                item.CircuitId = null;
            }
        }

        Update();
    }

    /// <summary>Number of devices and equipment items assigned to a circuit.</summary>
    internal int PointsOf(string circuitId)
        => _project.Rooms.Sum(r => r.Combinations.SelectMany(c => c.Fields).Count(f => f.CircuitId == circuitId)
                                   + r.Equipment.Where(e => e.CircuitId == circuitId).Sum(e => e.Kind == EquipmentKind.Cable ? 0 : (int)Math.Ceiling(e.Quantity)));

    internal Article? Find(string? articleNumber) => _catalog.Find(articleNumber);

    /// <summary>The single-line diagram of a circuit of this board.</summary>
    internal CircuitDiagram DiagramOf(Circuit circuit) => CircuitDiagram.Build(_project, _catalog, circuit);

    /// <summary>The RCD view model with the given id, or <see cref="NoRcd"/>.</summary>
    internal object GroupOf(string? rcdId) => Rcds.FirstOrDefault(r => r.Model.Id == rcdId) ?? (object)NoRcd;

    internal void RequestArrange() => ArrangeRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Sorts the RCDs by designation and the circuits by RCD and designation (<see cref="Board.Sort"/>) and puts the
    /// lists in that order.
    /// </summary>
    public void Arrange()
    {
        bool changed = Board.Sort();
        Order(Rcds, Board.Rcds, r => r.Model);
        // The grouped list view of WPF fails on a move between groups, so the circuits are put in again instead.
        if (!Circuits.Select(c => c.Model).SequenceEqual(Board.Circuits))
        {
            List<CircuitViewModel> circuits = [.. Board.Circuits.Select(m => Circuits.First(c => ReferenceEquals(c.Model, m)))];
            Circuits.Clear();
            foreach (CircuitViewModel circuit in circuits)
            {
                Circuits.Add(circuit);
            }
        }

        RefreshRcdOptions();
        foreach (CircuitViewModel circuit in Circuits)
        {
            circuit.GroupChanged();
        }

        if (changed)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private static void Order<TView, TModel>(ObservableCollection<TView> views, List<TModel> models, Func<TView, TModel> model)
        where TModel : class
    {
        for (int target = 0; target < models.Count; target++)
        {
            int current = target;
            while (current < views.Count && !ReferenceEquals(model(views[current]), models[target]))
            {
                current++;
            }

            if (current < views.Count && current != target)
            {
                views.Move(current, target);
            }
        }
    }

    internal IEnumerable<BoardIssue> IssuesOf(string circuitId) => _result.Of(circuitId);

    internal void Update()
    {
        Recheck();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Brings the RCD options in line with the board. The options are kept and moved rather than replaced, so that the
    /// selection of the circuits is not lost.
    /// </summary>
    internal void RefreshRcdOptions()
    {
        for (int i = RcdOptions.Count - 1; i > 0; i--)
        {
            if (!Board.Rcds.Any(r => r.Id == RcdOptions[i].Id))
            {
                RcdOptions.RemoveAt(i);
            }
        }

        for (int i = 0; i < Board.Rcds.Count; i++)
        {
            RcdSlot rcd = Board.Rcds[i];
            string name = string.IsNullOrWhiteSpace(rcd.Name) ? "FI" : rcd.Name;
            int index = -1;
            for (int j = 1; j < RcdOptions.Count; j++)
            {
                if (RcdOptions[j].Id == rcd.Id)
                {
                    index = j;
                    break;
                }
            }

            if (index < 0)
            {
                RcdOptions.Insert(i + 1, new CircuitRcdOption(rcd.Id, name));
                continue;
            }

            RcdOptions[index].Name = name;
            if (index != i + 1)
            {
                RcdOptions.Move(index, i + 1);
            }
        }
    }

    private void Recheck()
    {
        _result = BoardChecker.Check(_project, _catalog, _cables.Table);
        OnPropertyChanged(nameof(UsageText));
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(BoardIssues));
        foreach (CircuitViewModel circuit in Circuits)
        {
            circuit.Rechecked();
        }
    }
}

/// <summary>An RCD in the circuit list; <see cref="Id"/> null stands for "no RCD".</summary>
public sealed class CircuitRcdOption(string? id, string name) : ObservableObject
{
    private string _name = name;

    public string? Id { get; } = id;

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }
}

/// <summary>The group of the circuits that are behind no RCD.</summary>
public sealed class NoRcdGroup
{
    public string GroupHeader => "Ohne FI";
}

/// <summary>A residual current device of the board.</summary>
public sealed class RcdViewModel(RcdSlot model, BoardViewModel board) : ObservableObject
{
    public RcdSlot Model { get; } = model;

    /// <summary>Designation of the RCD in the board, for example "FI 1" (stored as its name).</summary>
    public string Name
    {
        get => Model.Name;
        set
        {
            if (Model.Name != value)
            {
                Model.Name = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(GroupHeader));
                board.RefreshRcdOptions();
                board.Update();
                board.RequestArrange();
            }
        }
    }

    /// <summary>Header of the circuit group behind this RCD: designation and article.</summary>
    public string GroupHeader => Article is { } article
        ? $"{Designation.Label(Model.Name, null, "FI")} · {article.Brand} {article.Type}"
        : Designation.Label(Model.Name, null, "FI");

    public Article? Article
    {
        get => board.Find(Model.ArticleNumber);
        set
        {
            if (value is not null && value.ArticleNumber != Model.ArticleNumber)
            {
                Model.ArticleNumber = value.ArticleNumber;
                OnPropertyChanged();
                OnPropertyChanged(nameof(GroupHeader));
                board.Update();
            }
        }
    }
}

/// <summary>A circuit of the board.</summary>
public sealed class CircuitViewModel : ObservableObject
{
    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    private readonly BoardViewModel _board;
    private string _lengthText;

    public CircuitViewModel(Circuit model, BoardViewModel board)
    {
        Model = model;
        _board = board;
        _lengthText = model.CableLengthM?.ToString("0.##", s_german) ?? string.Empty;
    }

    /// <summary>False when the sections of the wiring have lengths; the length is then their sum.</summary>
    public bool CanEditLength => Model.WiringLengthM is null;

    public Circuit Model { get; }

    public BoardViewModel Board => _board;

    /// <summary>Designation of the MCB in the board, for example "F3"; the list is sorted by it.</summary>
    public string Designation
    {
        get => Model.Designation;
        set
        {
            string designation = value?.Trim() ?? string.Empty;
            if (Model.Designation != designation)
            {
                Model.Designation = designation;
                OnPropertyChanged();
                _board.Update();
                _board.RequestArrange();
            }
        }
    }

    /// <summary>The RCD the circuit is grouped under, or the group of circuits without RCD.</summary>
    public object Group => _board.GroupOf(Model.RcdId);

    public string Name
    {
        get => Model.Name;
        set
        {
            if (Model.Name != value)
            {
                Model.Name = value;
                OnPropertyChanged();
                _board.Update();
            }
        }
    }

    public string? RcdId
    {
        get => Model.RcdId;
        set
        {
            if (Model.RcdId != value)
            {
                Model.RcdId = value;
                OnPropertyChanged();
                _board.Update();
                _board.RequestArrange();
            }
        }
    }

    public Article? Breaker
    {
        get => _board.Find(Model.BreakerArticleNumber);
        set
        {
            if (value is not null && value.ArticleNumber != Model.BreakerArticleNumber)
            {
                Model.BreakerArticleNumber = value.ArticleNumber;
                OnPropertyChanged();
                _board.Update();
            }
        }
    }

    public string? CableType
    {
        get => Model.CableType;
        set
        {
            string? type = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if (Model.CableType != type)
            {
                Model.CableType = type;
                OnPropertyChanged();
                _board.Update();
            }
        }
    }

    /// <summary>Cable length in metres as text; an invalid entry is kept as text and not saved.</summary>
    public string LengthText
    {
        get => Model.WiringLengthM is { } wiring ? wiring.ToString("0.##", s_german) : _lengthText;
        set
        {
            if (!CanEditLength || !SetProperty(ref _lengthText, value))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(value))
            {
                Model.CableLengthM = null;
            }
            else if (decimal.TryParse(value.Replace("m", string.Empty, StringComparison.Ordinal).Trim(), NumberStyles.Number, s_german, out decimal length) && length > 0)
            {
                Model.CableLengthM = Math.Round(length, 1);
            }
            else
            {
                return;
            }

            _board.Update();
        }
    }

    public int Points => _board.PointsOf(Model.Id);

    public CheckState State => _board.IssuesOf(Model.Id).Select(i => i.State).DefaultIfEmpty(CheckState.Ok).Max();

    public string IssueText => string.Join("\n", _board.IssuesOf(Model.Id).Select(i => i.Text));

    internal void RcdChanged() => OnPropertyChanged(nameof(RcdId));

    internal void GroupChanged() => OnPropertyChanged(nameof(Group));

    /// <summary>The wiring of the circuit changed: its length may now come from the sections.</summary>
    internal void WiringChanged()
    {
        OnPropertyChanged(nameof(LengthText));
        OnPropertyChanged(nameof(CanEditLength));
        _board.Update();
    }

    internal void Rechecked()
    {
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(IssueText));
        OnPropertyChanged(nameof(Points));
    }
}
