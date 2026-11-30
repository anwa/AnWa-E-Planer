using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;

using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;

namespace AnWaEPlaner.ViewModels;

/// <summary>Base class with property change notification.</summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(name);
        return true;
    }
}

/// <summary>
/// The planning of the project in the main window: rooms, their combinations and the material list. Every change is
/// written into the <see cref="Project"/> model at once and reported through <see cref="ProjectChanged"/>, so that the
/// window can save it.
/// </summary>
public sealed class PlanningViewModel : ObservableObject
{
    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    private RoomViewModel? _selectedRoom;
    private string _orderTotalText = string.Empty;
    private string _materialHint = string.Empty;

    public PlanningViewModel(Project project, ICatalogStore catalog)
    {
        Project = project;
        Catalog = catalog;
        Reload();
    }

    public Project Project { get; }

    public ICatalogStore Catalog { get; }

    public event EventHandler? ProjectChanged;

    public ObservableCollection<RoomViewModel> Rooms { get; } = [];

    public ObservableCollection<MaterialRow> Material { get; } = [];

    public IReadOnlyList<Article> Frames { get; private set; } = [];

    public RoomViewModel? SelectedRoom
    {
        get => _selectedRoom;
        set
        {
            if (SetProperty(ref _selectedRoom, value))
            {
                OnPropertyChanged(nameof(HasRoom));
            }
        }
    }

    public bool HasRoom => _selectedRoom is not null;

    public string OrderTotalText
    {
        get => _orderTotalText;
        private set => SetProperty(ref _orderTotalText, value);
    }

    public string MaterialHint
    {
        get => _materialHint;
        private set => SetProperty(ref _materialHint, value);
    }

    /// <summary>The material list of the current planning.</summary>
    public MaterialList BuildMaterialList() => MaterialList.Build(Project, Catalog);

    /// <summary>Rebuilds all rows from the model, for example after the catalog changed.</summary>
    public void Reload()
    {
        int selected = _selectedRoom is null ? 0 : Rooms.IndexOf(_selectedRoom);
        Frames = [.. Catalog.Articles.Where(a => a.Kind == ArticleKind.Frame)];
        OnPropertyChanged(nameof(Frames));
        Rooms.Clear();
        foreach (Room room in Project.Rooms)
        {
            Rooms.Add(new RoomViewModel(room, this));
        }

        SelectedRoom = Rooms.Count == 0 ? null : Rooms[Math.Clamp(selected, 0, Rooms.Count - 1)];
        RefreshMaterial();
    }

    public void AddRoom(string name)
    {
        var room = new Room { Name = name.Trim() };
        Project.Rooms.Add(room);
        var model = new RoomViewModel(room, this);
        Rooms.Add(model);
        SelectedRoom = model;
        Changed();
    }

    public void RemoveRoom(RoomViewModel room)
    {
        int index = Rooms.IndexOf(room);
        Project.Rooms.Remove(room.Model);
        Rooms.Remove(room);
        SelectedRoom = Rooms.Count == 0 ? null : Rooms[Math.Clamp(index, 0, Rooms.Count - 1)];
        Changed();
    }

    /// <summary>Called by every row after it changed the model.</summary>
    internal void Changed()
    {
        RefreshMaterial();
        ProjectChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RefreshMaterial()
    {
        MaterialList list = BuildMaterialList();
        Material.Clear();
        foreach (MaterialRow row in list.Rows)
        {
            Material.Add(row);
        }

        OrderTotalText = list.OrderTotal.ToString("C", s_german);
        int incomplete = Rooms.SelectMany(r => r.Combinations).Count(c => c.State == CheckState.Error);
        var hints = new List<string>();
        if (list.MissingPrices > 0)
        {
            hints.Add($"{list.MissingPrices} Artikel ohne Preis sind nicht enthalten.");
        }

        if (incomplete > 0)
        {
            hints.Add($"{incomplete} Kombination(en) sind unvollständig.");
        }

        MaterialHint = string.Join(" ", hints);
    }
}

/// <summary>A room in the list.</summary>
public sealed class RoomViewModel : ObservableObject
{
    private readonly PlanningViewModel _owner;

    public RoomViewModel(Room model, PlanningViewModel owner)
    {
        Model = model;
        _owner = owner;
        foreach (Combination combination in model.Combinations)
        {
            Combinations.Add(new CombinationViewModel(combination, this, owner));
        }
    }

    public Room Model { get; }

    public ObservableCollection<CombinationViewModel> Combinations { get; } = [];

    public string Name
    {
        get => Model.Name;
        set
        {
            if (Model.Name != value)
            {
                Model.Name = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Summary));
                _owner.Changed();
            }
        }
    }

    /// <summary>Number of combinations and their state, for the room list.</summary>
    public string Summary
    {
        get
        {
            int count = Combinations.Count;
            int open = Combinations.Count(c => c.State == CheckState.Error);
            string text = count == 1 ? "1 Kombination" : $"{count} Kombinationen";
            return open == 0 ? text : $"{text}, {open} unvollständig";
        }
    }

    public void AddCombination()
    {
        var combination = new Combination { Location = $"Kombination {Combinations.Count + 1}" };
        Model.Combinations.Add(combination);
        Combinations.Add(new CombinationViewModel(combination, this, _owner));
        ContentChanged();
    }

    public void RemoveCombination(CombinationViewModel combination)
    {
        Model.Combinations.Remove(combination.Model);
        Combinations.Remove(combination);
        ContentChanged();
    }

    internal void ContentChanged()
    {
        OnPropertyChanged(nameof(Summary));
        _owner.Changed();
    }
}

/// <summary>A frame with its fields.</summary>
public sealed class CombinationViewModel : ObservableObject
{
    private readonly RoomViewModel _room;
    private readonly PlanningViewModel _owner;
    private CheckResult _result = new([]);

    public CombinationViewModel(Combination model, RoomViewModel room, PlanningViewModel owner)
    {
        Model = model;
        _room = room;
        _owner = owner;
        foreach (Field field in model.Fields)
        {
            Fields.Add(new FieldViewModel(field, Fields.Count + 1, this));
        }

        Recheck();
    }

    public Combination Model { get; }

    public RoomViewModel Room => _room;

    public ICatalogStore Catalog => _owner.Catalog;

    public IReadOnlyList<Article> Frames => _owner.Frames;

    public ObservableCollection<FieldViewModel> Fields { get; } = [];

    public string Location
    {
        get => Model.Location;
        set
        {
            if (Model.Location != value)
            {
                Model.Location = value;
                OnPropertyChanged();
                _owner.Changed();
            }
        }
    }

    public Article? Frame
    {
        get => Catalog.Find(Model.FrameArticleNumber);
        set
        {
            if (value is null || string.Equals(value.ArticleNumber, Model.FrameArticleNumber, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            Model.FrameArticleNumber = value.ArticleNumber;
            int gangs = value.Gangs ?? 1;
            while (Model.Fields.Count < gangs)
            {
                var added = new Field();
                Model.Fields.Add(added);
                Fields.Add(new FieldViewModel(added, Fields.Count + 1, this));
            }

            while (Model.Fields.Count > gangs)
            {
                Model.Fields.RemoveAt(Model.Fields.Count - 1);
                Fields.RemoveAt(Fields.Count - 1);
            }

            OnPropertyChanged();
            foreach (FieldViewModel gang in Fields)
            {
                gang.FrameChanged();
            }

            FieldChanged();
        }
    }

    public CheckState State => _result.State;

    public string StateText => _result.Summary;

    /// <summary>Findings of the whole combination; field findings are shown at the field.</summary>
    public IReadOnlyList<CheckIssue> Issues => [.. _result.Issues.Where(i => i.Field is null)];

    internal IEnumerable<CheckIssue> IssuesOf(int field) => _result.Issues.Where(i => i.Field == field);

    internal void FieldChanged()
    {
        Recheck();
        _room.ContentChanged();
    }

    private void Recheck()
    {
        _result = CombinationChecker.Check(Model, Catalog);
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(Issues));
        foreach (FieldViewModel field in Fields)
        {
            field.IssuesChanged();
        }
    }
}

/// <summary>One gang: device insert and cover.</summary>
public sealed class FieldViewModel : ObservableObject
{
    private readonly CombinationViewModel _combination;

    public FieldViewModel(Field model, int number, CombinationViewModel combination)
    {
        Model = model;
        Number = number;
        _combination = combination;
    }

    public Field Model { get; }

    public int Number { get; }

    public string Title => $"Feld {Number}";

    public IReadOnlyList<Article> Inserts => CombinationChecker.UsableInserts(_combination.Frame, _combination.Catalog.Articles);

    public IReadOnlyList<Article> Covers => CombinationChecker.CompatibleCovers(Insert, _combination.Frame, _combination.Catalog.Articles);

    public Article? Insert
    {
        get => _combination.Catalog.Find(Model.InsertArticleNumber);
        set
        {
            if (string.Equals(value?.ArticleNumber, Model.InsertArticleNumber, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            Model.InsertArticleNumber = value?.ArticleNumber;

            // A cover that does not fit the new insert is removed; a single fitting cover is chosen.
            IReadOnlyList<Article> covers = Covers;
            if (Model.CoverArticleNumber is not null && !covers.Any(c => string.Equals(c.ArticleNumber, Model.CoverArticleNumber, StringComparison.OrdinalIgnoreCase)))
            {
                Model.CoverArticleNumber = null;
            }

            if (Model.CoverArticleNumber is null && covers.Count == 1)
            {
                Model.CoverArticleNumber = covers[0].ArticleNumber;
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(Covers));
            OnPropertyChanged(nameof(Cover));
            OnPropertyChanged(nameof(CoverEnabled));
            OnPropertyChanged(nameof(CoverHint));
            _combination.FieldChanged();
        }
    }

    public Article? Cover
    {
        get => _combination.Catalog.Find(Model.CoverArticleNumber);
        set
        {
            if (string.Equals(value?.ArticleNumber, Model.CoverArticleNumber, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            Model.CoverArticleNumber = value?.ArticleNumber;
            OnPropertyChanged();
            _combination.FieldChanged();
        }
    }

    /// <summary>False when no insert is chosen or the insert brings its own cover.</summary>
    public bool CoverEnabled => Insert is { IncludesCover: false };

    public string CoverHint => Insert switch
    {
        null => "Erst ein Gerät wählen",
        { IncludesCover: true } => "Abdeckung im Gerät enthalten",
        _ => Covers.Count == 0 ? "Keine passende Abdeckung im Katalog" : "Abdeckung",
    };

    public CheckState State => _combination.IssuesOf(Number).Select(i => i.State).DefaultIfEmpty(CheckState.Ok).Max();

    public string IssueText => string.Join("\n", _combination.IssuesOf(Number).Select(i => i.Text));

    /// <summary>Background of the findings, for the tool tip.</summary>
    public string? IssueDetail => _combination.IssuesOf(Number).Select(i => i.Detail).OfType<string>().Distinct().ToList() is { Count: > 0 } details
        ? string.Join("\n\n", details)
        : null;

    public bool HasIssues => _combination.IssuesOf(Number).Any();

    internal void FrameChanged()
    {
        OnPropertyChanged(nameof(Inserts));
        OnPropertyChanged(nameof(Covers));
    }

    internal void IssuesChanged()
    {
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(IssueText));
        OnPropertyChanged(nameof(IssueDetail));
        OnPropertyChanged(nameof(HasIssues));
    }
}
