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

    public Board Board => _project.Board;

    public IReadOnlyList<Article> Enclosures { get; private set; } = [];

    public IReadOnlyList<Article> RcdArticles { get; private set; } = [];

    public IReadOnlyList<Article> Breakers { get; private set; } = [];

    public IReadOnlyList<string> CableTypes { get; private set; } = [];

    public ObservableCollection<RcdViewModel> Rcds { get; } = [];

    public ObservableCollection<CircuitViewModel> Circuits { get; } = [];

    /// <summary>RCDs for the circuit list, with "none" first.</summary>
    public ObservableCollection<CircuitRcdOption> RcdOptions { get; } = [];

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

        RefreshRcdOptions();
        Recheck();
    }

    public void AddRcd()
    {
        var rcd = new RcdSlot
        {
            Name = $"FI {Board.Rcds.Count + 1}",
            ArticleNumber = RcdArticles.FirstOrDefault(a => a.Type == "CDA440D")?.ArticleNumber ?? RcdArticles.FirstOrDefault()?.ArticleNumber,
        };
        Board.Rcds.Add(rcd);
        Rcds.Add(new RcdViewModel(rcd, this));
        RefreshRcdOptions();
        Update();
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
    }

    public void AddCircuit()
    {
        var circuit = new Circuit
        {
            Name = $"Stromkreis {Board.Circuits.Count + 1}",
            RcdId = Board.Rcds.FirstOrDefault()?.Id,
            BreakerArticleNumber = Breakers.FirstOrDefault(a => a.Type == "MBN116")?.ArticleNumber,
        };
        Board.Circuits.Add(circuit);
        Circuits.Add(new CircuitViewModel(circuit, this));
        Update();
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

    internal IEnumerable<BoardIssue> IssuesOf(string circuitId) => _result.Of(circuitId);

    internal void Update()
    {
        Recheck();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void RefreshRcdOptions()
    {
        RcdOptions.Clear();
        RcdOptions.Add(new CircuitRcdOption(null, "kein FI"));
        foreach (RcdSlot rcd in Board.Rcds)
        {
            RcdOptions.Add(new CircuitRcdOption(rcd.Id, string.IsNullOrWhiteSpace(rcd.Name) ? "FI" : rcd.Name));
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
public sealed record CircuitRcdOption(string? Id, string Name);

/// <summary>A residual current device of the board.</summary>
public sealed class RcdViewModel(RcdSlot model, BoardViewModel board) : ObservableObject
{
    public RcdSlot Model { get; } = model;

    public string Name
    {
        get => Model.Name;
        set
        {
            if (Model.Name != value)
            {
                Model.Name = value;
                OnPropertyChanged();
                board.RefreshRcdOptions();
                foreach (CircuitViewModel circuit in board.Circuits)
                {
                    circuit.RcdChanged();
                }

                board.Update();
            }
        }
    }

    public Article? Article
    {
        get => board.Find(Model.ArticleNumber);
        set
        {
            if (value is not null && value.ArticleNumber != Model.ArticleNumber)
            {
                Model.ArticleNumber = value.ArticleNumber;
                OnPropertyChanged();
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

    public Circuit Model { get; }

    public BoardViewModel Board => _board;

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
        get => _lengthText;
        set
        {
            if (!SetProperty(ref _lengthText, value))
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

    internal void Rechecked()
    {
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(IssueText));
        OnPropertyChanged(nameof(Points));
    }
}
