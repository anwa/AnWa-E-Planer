using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Data;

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

/// <summary>A box article in a selection list; <see cref="ArticleNumber"/> null stands for "without article".</summary>
public sealed record BoxOption(string? ArticleNumber, string Text);

/// <summary>
/// The planning of the project in the main window: floors, rooms, their combinations and equipment, the minimum
/// equipment check and the material list. Every change is written into the <see cref="Project"/> model at once and
/// reported through <see cref="ProjectChanged"/>, so that the window can save it.
/// </summary>
public sealed class PlanningViewModel : ObservableObject
{
    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    private RoomViewModel? _selectedRoom;
    private string _orderTotalText = string.Empty;
    private string _materialHint = string.Empty;

    public PlanningViewModel(Project project, ICatalogStore catalog, IMinimumEquipmentStore minimum)
    {
        Project = project;
        Catalog = catalog;
        Minimum = minimum;
        var view = new ListCollectionView(Rooms);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(RoomViewModel.Floor)));
        view.SortDescriptions.Add(new SortDescription(nameof(RoomViewModel.FloorIndex), ListSortDirection.Ascending));
        view.SortDescriptions.Add(new SortDescription(nameof(RoomViewModel.Order), ListSortDirection.Ascending));
        RoomsView = view;
        Reload();
    }

    public Project Project { get; }

    public ICatalogStore Catalog { get; }

    public IMinimumEquipmentStore Minimum { get; }

    public event EventHandler? ProjectChanged;

    public ObservableCollection<RoomViewModel> Rooms { get; } = [];

    /// <summary>The rooms grouped by floor, in the order of the floors.</summary>
    public ICollectionView RoomsView { get; }

    public ObservableCollection<string> Floors { get; } = [];

    public ObservableCollection<MaterialRow> Material { get; } = [];

    public ObservableCollection<EquipmentRow> EquipmentMaterial { get; } = [];

    public IReadOnlyList<Article> Frames { get; private set; } = [];

    /// <summary>Room types of the minimum equipment table, with an empty entry for "no type".</summary>
    public IReadOnlyList<string> RoomTypes { get; private set; } = [];

    /// <summary>Box articles of the catalog for the device boxes.</summary>
    public IReadOnlyList<Article> Boxes { get; private set; } = [];

    /// <summary>Box article the device boxes are ordered as; the first box of the catalog when none is chosen.</summary>
    public Article? DeviceBox
    {
        get => Catalog.Find(Project.DeviceBoxArticleNumber) ?? Boxes.FirstOrDefault();
        set
        {
            if (value is not null && value.ArticleNumber != Project.DeviceBoxArticleNumber)
            {
                Project.DeviceBoxArticleNumber = value.ArticleNumber;
                OnPropertyChanged();
                Changed();
            }
        }
    }

    /// <summary>Box articles for the junction boxes of the wiring, with "without article" first.</summary>
    public IReadOnlyList<BoxOption> JunctionBoxOptions { get; private set; } = [];

    /// <summary>Box article the junction boxes of the wiring are ordered as; null lists them without article.</summary>
    public string? JunctionBoxArticleNumber
    {
        get => Project.JunctionBoxArticleNumber;
        set
        {
            if (value != Project.JunctionBoxArticleNumber)
            {
                Project.JunctionBoxArticleNumber = value;
                OnPropertyChanged();
                Changed();
            }
        }
    }

    /// <summary>The circuits of the board, with "not assigned" first.</summary>
    public IReadOnlyList<CircuitOption> CircuitOptions { get; private set; } = [];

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

    /// <summary>Rebuilds all rows from the model, for example after the catalog or the minimum table changed.</summary>
    public void Reload()
    {
        Room? selected = _selectedRoom?.Model;
        Frames = [.. Catalog.Articles.Where(a => a.Kind == ArticleKind.Frame)];
        RoomTypes = [string.Empty, .. Minimum.Table.RoomTypes];
        Boxes = [.. Catalog.Articles.Where(a => a.Kind == ArticleKind.Box)];
        OnPropertyChanged(nameof(Boxes));
        JunctionBoxOptions = [new BoxOption(null, "ohne Artikel (nur gezählt)"), .. Boxes.Select(b => new BoxOption(b.ArticleNumber, b.DisplayName))];
        OnPropertyChanged(nameof(JunctionBoxOptions));
        OnPropertyChanged(nameof(JunctionBoxArticleNumber));
        OnPropertyChanged(nameof(DeviceBox));
        CircuitOptions = [new CircuitOption(null, "kein Stromkreis"), .. Project.Board.Circuits.Select(c => new CircuitOption(c.Id, c.Label))];
        OnPropertyChanged(nameof(CircuitOptions));
        OnPropertyChanged(nameof(Frames));
        OnPropertyChanged(nameof(RoomTypes));
        Floors.Clear();
        foreach (string floor in Project.Floors)
        {
            Floors.Add(floor);
        }

        Rooms.Clear();
        foreach (Room room in Project.Rooms)
        {
            Rooms.Add(new RoomViewModel(room, this));
        }

        SelectedRoom = Rooms.FirstOrDefault(r => r.Model == selected) ?? RoomsView.Cast<RoomViewModel>().FirstOrDefault();
        RefreshMaterial();
    }

    public void AddRoom(string name, string floor)
    {
        var room = new Room { Name = name.Trim(), Floor = floor };
        Project.Rooms.Add(room);
        var model = new RoomViewModel(room, this);
        Rooms.Add(model);
        SelectedRoom = model;
        Changed();
    }

    public void RemoveRoom(RoomViewModel room)
    {
        Project.Rooms.Remove(room.Model);
        Rooms.Remove(room);
        SelectedRoom = RoomsView.Cast<RoomViewModel>().FirstOrDefault();
        Changed();
    }

    /// <summary>Replaces the floors (order and names); rooms of a renamed floor follow it. <paramref name="renames"/> maps old to new names.</summary>
    public void SetFloors(IReadOnlyList<string> floors, IReadOnlyDictionary<string, string> renames)
    {
        foreach (Room room in Project.Rooms)
        {
            if (renames.TryGetValue(room.Floor, out string? renamed))
            {
                room.Floor = renamed;
            }
        }

        Project.Floors = [.. floors];
        Project.Normalize();
        Reload();
        Changed();
    }

    internal int FloorIndexOf(string floor)
    {
        int index = Project.Floors.FindIndex(f => string.Equals(f, floor, StringComparison.CurrentCultureIgnoreCase));
        return index < 0 ? int.MaxValue : index;
    }

    internal int OrderOf(Room room) => Project.Rooms.IndexOf(room);

    /// <summary>Called by every row after it changed the model.</summary>
    internal void Changed()
    {
        RefreshMaterial();
        ProjectChanged?.Invoke(this, EventArgs.Empty);
    }

    internal void RefreshGrouping() => RoomsView.Refresh();

    private void RefreshMaterial()
    {
        MaterialList list = BuildMaterialList();
        Material.Clear();
        foreach (MaterialRow row in list.Rows)
        {
            Material.Add(row);
        }

        EquipmentMaterial.Clear();
        foreach (EquipmentRow row in list.Equipment)
        {
            EquipmentMaterial.Add(row);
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

/// <summary>A room: its data, combinations, further equipment and minimum equipment check.</summary>
public sealed class RoomViewModel : ObservableObject
{
    private static readonly CultureInfo s_german = CultureInfo.GetCultureInfo("de-DE");

    private readonly PlanningViewModel _owner;
    private RoomRequirementResult _requirement = new([], null);
    private string _areaText;

    public RoomViewModel(Room model, PlanningViewModel owner)
    {
        Model = model;
        _owner = owner;
        _areaText = model.AreaM2?.ToString("0.##", s_german) ?? string.Empty;
        foreach (Combination combination in model.Combinations)
        {
            Combinations.Add(new CombinationViewModel(combination, this, owner));
        }

        foreach (EquipmentItem item in model.Equipment)
        {
            Equipment.Add(new EquipmentItemViewModel(item, this));
        }

        Recheck();
    }

    public Room Model { get; }

    public ObservableCollection<CombinationViewModel> Combinations { get; } = [];

    public ObservableCollection<EquipmentItemViewModel> Equipment { get; } = [];

    public IReadOnlyList<string> Floors => _owner.Floors;

    /// <summary>
    /// The room types of the table, plus the type of this room when the table does not have it. Otherwise the selection
    /// list could not show the saved type and kept showing the type of the room selected before.
    /// </summary>
    public IReadOnlyList<string> RoomTypes =>
        _owner.RoomTypes.Contains(RoomType) ? _owner.RoomTypes : [.. _owner.RoomTypes, RoomType];

    public IReadOnlyList<CircuitOption> CircuitOptions => _owner.CircuitOptions;

    public int FloorIndex => _owner.FloorIndexOf(Model.Floor);

    public int Order => _owner.OrderOf(Model);

    public string Name
    {
        get => Model.Name;
        set
        {
            if (Model.Name != value)
            {
                Model.Name = value;
                OnPropertyChanged();
                _owner.Changed();
            }
        }
    }

    public string Floor
    {
        get => Model.Floor;
        set
        {
            if (!string.IsNullOrWhiteSpace(value) && Model.Floor != value)
            {
                Model.Floor = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FloorIndex));
                _owner.RefreshGrouping();
                _owner.Changed();
            }
        }
    }

    /// <summary>Room type; the empty text stands for "none".</summary>
    public string RoomType
    {
        get => Model.RoomType ?? string.Empty;
        set
        {
            string? type = string.IsNullOrWhiteSpace(value) ? null : value;
            if (Model.RoomType != type)
            {
                Model.RoomType = type;
                OnPropertyChanged();
                ContentChanged();
            }
        }
    }

    /// <summary>Floor area as text; an invalid entry is kept as text and not saved.</summary>
    public string AreaText
    {
        get => _areaText;
        set
        {
            if (!SetProperty(ref _areaText, value))
            {
                return;
            }

            double? area = null;
            if (!string.IsNullOrWhiteSpace(value))
            {
                if (!double.TryParse(value.Replace("m²", string.Empty, StringComparison.Ordinal).Trim(), NumberStyles.Number, s_german, out double parsed) || parsed <= 0)
                {
                    AreaError = "Fläche als Zahl in m² eingeben, z. B. 14,5";
                    return;
                }

                area = Math.Round(parsed, 2);
            }

            AreaError = null;
            Model.AreaM2 = area;
            ContentChanged();
        }
    }

    private string? _areaError;

    public string? AreaError
    {
        get => _areaError;
        private set
        {
            if (SetProperty(ref _areaError, value))
            {
                OnPropertyChanged(nameof(HasAreaError));
            }
        }
    }

    public bool HasAreaError => _areaError is not null;

    /// <summary>Number of combinations and their state, for the room list.</summary>
    public string Summary
    {
        get
        {
            int count = Combinations.Count;
            int open = Combinations.Count(c => c.State == CheckState.Error);
            string text = count == 1 ? "1 Kombination" : $"{count} Kombinationen";
            if (Model.RoomType is not null)
            {
                text = $"{Model.RoomType} · {text}";
            }

            return open == 0 ? text : $"{text}, {open} unvollständig";
        }
    }

    public IReadOnlyList<RequirementLine> RequirementLines => _requirement.Lines;

    public RequirementState RequirementState => _requirement.State;

    public string RequirementSummary => _requirement.State switch
    {
        RequirementState.Ok => "Erfüllt",
        RequirementState.Warning => "Unter Mindestausstattung",
        _ => "Nicht geprüft",
    };

    public string? RequirementNote => _requirement.Note;

    public bool HasRequirementNote => _requirement.Note is not null;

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

    /// <summary>Moves a combination to the position of <paramref name="target"/>, for drag and drop.</summary>
    public void MoveCombination(CombinationViewModel combination, CombinationViewModel target)
    {
        int from = Combinations.IndexOf(combination);
        int to = Combinations.IndexOf(target);
        if (from >= 0 && to >= 0 && Model.MoveCombination(from, to))
        {
            Combinations.Move(from, to);
            ContentChanged();
        }
    }

    public void AddEquipment(EquipmentKind kind)
    {
        var item = new EquipmentItem { Kind = kind, Quantity = kind == EquipmentKind.Cable ? 10 : 1 };
        Model.Equipment.Add(item);
        Equipment.Add(new EquipmentItemViewModel(item, this));
        ContentChanged();
    }

    public void RemoveEquipment(EquipmentItemViewModel item)
    {
        Model.Equipment.Remove(item.Model);
        Equipment.Remove(item);
        ContentChanged();
    }

    internal void ContentChanged()
    {
        Recheck();
        OnPropertyChanged(nameof(Summary));
        _owner.Changed();
    }

    private void Recheck()
    {
        _requirement = RoomRequirementCheck.Check(Model, _owner.Minimum.Table, _owner.Catalog);
        OnPropertyChanged(nameof(RequirementLines));
        OnPropertyChanged(nameof(RequirementState));
        OnPropertyChanged(nameof(RequirementSummary));
        OnPropertyChanged(nameof(RequirementNote));
        OnPropertyChanged(nameof(HasRequirementNote));
    }
}

/// <summary>A kind of further equipment with its German name, for selection lists.</summary>
public sealed record EquipmentKindOption(EquipmentKind Kind, string Text);

/// <summary>A further equipment item of a room.</summary>
public sealed class EquipmentItemViewModel : ObservableObject
{
    private readonly RoomViewModel _room;

    public EquipmentItemViewModel(EquipmentItem model, RoomViewModel room)
    {
        Model = model;
        _room = room;
    }

    public static IReadOnlyList<EquipmentKindOption> Kinds { get; } =
        [.. Enum.GetValues<EquipmentKind>().Select(k => new EquipmentKindOption(k, EquipmentItem.KindName(k)))];

    public EquipmentItem Model { get; }

    public RoomViewModel Room => _room;

    public EquipmentKind Kind
    {
        get => Model.Kind;
        set
        {
            if (Model.Kind != value)
            {
                Model.Kind = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Unit));
                _room.ContentChanged();
            }
        }
    }

    public string Description
    {
        get => Model.Description;
        set
        {
            if (Model.Description != value)
            {
                Model.Description = value;
                OnPropertyChanged();
                _room.ContentChanged();
            }
        }
    }

    /// <summary>Quantity; negative values are not taken over.</summary>
    public decimal Quantity
    {
        get => Model.Quantity;
        set
        {
            if (value >= 0 && Model.Quantity != value)
            {
                Model.Quantity = value;
                OnPropertyChanged();
                _room.ContentChanged();
            }
        }
    }

    public string Unit => EquipmentItem.UnitOf(Model.Kind);

    public IReadOnlyList<CircuitOption> CircuitOptions => _room.CircuitOptions;

    public string? CircuitId
    {
        get => Model.CircuitId;
        set
        {
            if (Model.CircuitId != value)
            {
                Model.CircuitId = value;
                OnPropertyChanged();
                _room.ContentChanged();
            }
        }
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

    /// <summary>True while this combination is dragged to another position.</summary>
    public bool IsDragged
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>The dragged combination would be dropped above this one.</summary>
    public bool DropAbove
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>The dragged combination would be dropped below this one.</summary>
    public bool DropBelow
    {
        get;
        set => SetProperty(ref field, value);
    }

    public ICatalogStore Catalog => _owner.Catalog;

    public IReadOnlyList<Article> Frames => _owner.Frames;

    public IReadOnlyList<CircuitOption> CircuitOptions => _owner.CircuitOptions;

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

    public IReadOnlyList<CircuitOption> CircuitOptions => _combination.CircuitOptions;

    public string? CircuitId
    {
        get => Model.CircuitId;
        set
        {
            if (Model.CircuitId != value)
            {
                Model.CircuitId = value;
                OnPropertyChanged();
                _combination.FieldChanged();
            }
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
