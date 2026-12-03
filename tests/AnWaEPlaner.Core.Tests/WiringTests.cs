using AnWaEPlaner.Core.Catalog;
using AnWaEPlaner.Core.Planning;
using AnWaEPlaner.Core.Projects;
using AnWaEPlaner.Core.Services;

namespace AnWaEPlaner.Core.Tests;

public sealed class WiringTests
{
    private const string Box = "12.1555-05";

    private static Project Project()
    {
        var circuit = new Circuit { Id = "c1", Designation = "F1", Name = "Licht", BreakerArticleNumber = "04.MBN116", CableType = "NYM-J 3×1,5", CableLengthM = 30 };
        return new Project
        {
            Name = "Testhaus",
            Floors = ["Erdgeschoss"],
            Board = new Board { Circuits = [circuit] },
            Rooms =
            [
                new Room
                {
                    Name = "Flur", Floor = "Erdgeschoss",
                    Combinations =
                    [
                        new Combination { Id = "k1", Location = "Tür", Fields = [new Field { InsertArticleNumber = TestCatalog.TwoWay, CircuitId = "c1" }] },
                    ],
                    Equipment = [new EquipmentItem { Id = "e1", Kind = EquipmentKind.LightOutlet, Quantity = 2, CircuitId = "c1" }],
                },
            ],
        };
    }

    private static CableTable Cables() => new()
    {
        Confirmed = true,
        Rows = [new CableRow { CableType = "NYM-J 3×1,5", MaxBreakerA = 16 }, new CableRow { CableType = "NYM-J 3×2,5", MaxBreakerA = 20 }],
    };

    [Fact]
    public void Default_wiring_has_the_feed_a_box_per_room_and_every_point_connected()
    {
        using var catalog = new TestCatalog();
        Project project = Project();

        CircuitWiring wiring = WiringLayout.Default(CircuitDiagram.Build(project, catalog.Store, project.Board.Circuits[0]));

        Assert.Single(wiring.Nodes, n => n.Kind == WiringNodeKind.Feed);
        Assert.Equal("Flur · Erdgeschoss", Assert.Single(wiring.Nodes, n => n.Kind == WiringNodeKind.JunctionBox).Label);
        Assert.Equal(["c:k1", "e:e1:0", "e:e1:1"], wiring.Nodes.Where(n => n.Kind == WiringNodeKind.Point).Select(n => n.PointKey));
        Assert.All(wiring.Nodes, n => Assert.True(wiring.IsConnected(n.Id)));
        Assert.Equal(4, wiring.Sections.Count);
    }

    [Fact]
    public void Sync_removes_points_that_left_and_adds_new_ones_unconnected()
    {
        using var catalog = new TestCatalog();
        Project project = Project();
        Circuit circuit = project.Board.Circuits[0];
        circuit.Wiring = WiringLayout.Default(CircuitDiagram.Build(project, catalog.Store, circuit));

        // One light outlet less, a socket more.
        project.Rooms[0].Equipment[0].Quantity = 1;
        project.Rooms[0].Combinations.Add(new Combination { Id = "k2", Fields = [new Field { InsertArticleNumber = TestCatalog.Socket, CircuitId = "c1" }] });
        CircuitWiring synced = CircuitDiagram.Build(project, catalog.Store, circuit).Wiring!;

        Assert.DoesNotContain(synced.Nodes, n => n.PointKey == "e:e1:1");
        WiringNode added = Assert.Single(synced.Nodes, n => n.PointKey == "c:k2");
        Assert.False(synced.IsConnected(added.Id));
        Assert.True(added.Y > circuit.Wiring.Nodes.Max(n => n.Y));
        Assert.Equal(4, circuit.Wiring.Nodes.Count(n => n.Kind != WiringNodeKind.JunctionBox)); // the stored wiring is not changed by the sync

        BoardResult result = BoardChecker.Check(project, catalog.Store, Cables());
        Assert.Contains(result.Issues, i => i.Text.Contains("nicht alle Geräte angeschlossen", StringComparison.Ordinal));
    }

    [Fact]
    public void Connect_refuses_loops_and_doubles_and_remove_keeps_points()
    {
        var wiring = new CircuitWiring();
        var a = new WiringNode { Kind = WiringNodeKind.JunctionBox };
        var b = new WiringNode { Kind = WiringNodeKind.Point, PointKey = "c:x" };
        wiring.Nodes.AddRange([a, b]);

        Assert.NotNull(wiring.Connect(a.Id, b.Id));
        Assert.Null(wiring.Connect(b.Id, a.Id));
        Assert.Null(wiring.Connect(a.Id, a.Id));

        wiring.Remove(b.Id);
        Assert.Contains(b, wiring.Nodes);
        Assert.Empty(wiring.Sections);
        wiring.Remove(a.Id);
        Assert.DoesNotContain(a, wiring.Nodes);
    }

    [Fact]
    public void Section_lengths_replace_the_cable_length_per_cable_type()
    {
        using var catalog = new TestCatalog();
        Project project = Project();
        Circuit circuit = project.Board.Circuits[0];
        circuit.Wiring = WiringLayout.Default(CircuitDiagram.Build(project, catalog.Store, circuit));
        circuit.Wiring.Sections[0].LengthM = 12;
        circuit.Wiring.Sections[1].LengthM = 3.5m;
        circuit.Wiring.Sections[2].LengthM = 4;
        circuit.Wiring.Sections[2].CableType = "NYM-J 3×2,5";

        Assert.Equal([("NYM-J 3×1,5", 15.5m), ("NYM-J 3×2,5", 4m)], circuit.CableRuns());
        Assert.Equal(19.5m, circuit.WiringLengthM);
        Assert.Equal(19.5m, CircuitDiagram.Build(project, catalog.Store, circuit).CableLengthM);
    }

    [Fact]
    public void Junction_boxes_are_ordered_as_the_chosen_box_or_listed_without_article()
    {
        using var catalog = new TestCatalog();
        Project project = Project();
        Circuit circuit = project.Board.Circuits[0];
        circuit.Wiring = WiringLayout.Default(CircuitDiagram.Build(project, catalog.Store, circuit));
        circuit.Wiring.Nodes.Add(new WiringNode { Kind = WiringNodeKind.JunctionBox, Label = "AD 2" });

        MaterialList without = MaterialList.Build(project, catalog.Store);
        Assert.Contains(without.Equipment, e => e.KindText == MaterialList.JunctionBoxName && e.Quantity == 2);

        project.JunctionBoxArticleNumber = Box;
        MaterialList with = MaterialList.Build(project, catalog.Store);
        Assert.DoesNotContain(with.Equipment, e => e.KindText == MaterialList.JunctionBoxName);
        Assert.Contains("2 Abzweigdosen laut Verdrahtung", with.Rows.Single(r => r.ArticleNumber == Box).Note, StringComparison.Ordinal);
    }

    [Fact]
    public void Board_check_covers_the_cable_types_of_the_sections()
    {
        using var catalog = new TestCatalog();
        Project project = Project();
        Circuit circuit = project.Board.Circuits[0];
        circuit.BreakerArticleNumber = "04.MBN120";
        circuit.CableType = "NYM-J 3×2,5";
        circuit.Wiring = WiringLayout.Default(CircuitDiagram.Build(project, catalog.Store, circuit));
        circuit.Wiring.Sections[1].CableType = "NYM-J 3×1,5";

        BoardResult result = BoardChecker.Check(project, catalog.Store, Cables());

        Assert.Contains(result.Issues, i => i.State == CheckState.Error && i.Text.Contains("NYM-J 3×1,5 erlaubt", StringComparison.Ordinal));
    }

    [Fact]
    public void Universal_switch_is_drawn_as_its_use()
    {
        using var catalog = new TestCatalog();
        Project project = Project();
        Field field = project.Rooms[0].Combinations[0].Fields[0];

        Assert.Equal(DiagramSymbol.SwitchOff, CircuitDiagram.Build(project, catalog.Store, project.Board.Circuits[0]).Points.First().Symbols[0].Symbol);
        field.SwitchUse = SwitchKind.TwoWay;
        CircuitDiagram diagram = CircuitDiagram.Build(project, catalog.Store, project.Board.Circuits[0]);
        Assert.Equal(DiagramSymbol.SwitchTwoWay, diagram.Points.First().Symbols[0].Symbol);
        Assert.Same(field, Assert.Single(diagram.Points.First().UniversalSwitches!));
    }

    [Fact]
    public void Planned_wiring_is_drawn_with_lengths_hits_and_unconnected_points()
    {
        using var catalog = new TestCatalog();
        Project project = Project();
        Circuit circuit = project.Board.Circuits[0];
        circuit.Wiring = WiringLayout.Default(CircuitDiagram.Build(project, catalog.Store, circuit));
        WiringSection section = circuit.Wiring.Sections[1];
        section.LengthM = 3.5m;
        WiringNode lamp = circuit.Wiring.Nodes.Last();
        circuit.Wiring.Sections.RemoveAll(s => s.ToId == lamp.Id);

        DiagramDrawing drawing = DiagramDrawing.Of(CircuitDiagram.Build(project, catalog.Store, circuit), new DateTime(2026, 12, 2), new DiagramSelection(SectionId: section.Id));

        string[] texts = [.. drawing.Elements.OfType<DiagramText>().Select(t => t.Text)];
        Assert.Contains("3,5 m", texts);
        Assert.Contains("nicht angeschlossen", texts);
        Assert.Contains(drawing.Elements, e => e.Tone == DiagramTone.Selected);
        Assert.Equal(new DiagramHit(lamp.Id, false), drawing.HitTest(lamp.X, lamp.Y + 20));
        WiringNode box = circuit.Wiring.Find(section.FromId)!;
        WiringNode target = circuit.Wiring.Find(section.ToId)!;
        Assert.Equal(new DiagramHit(section.Id, true), drawing.HitTest(box.X + 24 + ((target.X - box.X - 24) / 4), box.Y + 24));
    }

    [Fact]
    public void Cables_leave_a_box_diagonally_unless_aligned_or_straight()
    {
        (double, double) box = (100, 100);

        Assert.Equal([(100.0, 100.0), (124.0, 124.0), (300.0, 124.0), (300.0, 200.0)], DiagramDrawing.Route(box, WiringNodeKind.JunctionBox, (300, 200), WiringNodeKind.Point));
        Assert.Equal([(100.0, 100.0), (124.0, 76.0), (300.0, 76.0), (300.0, 20.0)], DiagramDrawing.Route(box, WiringNodeKind.JunctionBox, (300, 20), WiringNodeKind.Point));
        Assert.Equal([(100.0, 100.0), (100.0, 200.0)], DiagramDrawing.Route(box, WiringNodeKind.JunctionBox, (100, 200), WiringNodeKind.Point));
        Assert.Equal([(100.0, 100.0), (300.0, 100.0), (300.0, 200.0)], DiagramDrawing.Route(box, WiringNodeKind.JunctionBox, (300, 200), WiringNodeKind.Point, straightExit: true));

        // Towards a box from a device, the same diagonal exit at the box.
        Assert.Equal([(300.0, 200.0), (300.0, 124.0), (124.0, 124.0), (100.0, 100.0)], DiagramDrawing.Route((300, 200), WiringNodeKind.Point, box, WiringNodeKind.JunctionBox));
    }

    [Fact]
    public void Cables_meet_a_switch_at_its_circle_and_circles_are_white()
    {
        using var catalog = new TestCatalog();
        Project project = Project();
        Circuit circuit = project.Board.Circuits[0];
        CircuitDiagram diagram = CircuitDiagram.Build(project, catalog.Store, circuit);
        circuit.Wiring = WiringLayout.Default(diagram);
        WiringNode switchNode = circuit.Wiring.Nodes.Single(n => n.PointKey == "c:k1");

        Assert.Equal((switchNode.X, switchNode.Y + 24), DiagramDrawing.ConnectionOf(switchNode, diagram.Points.First()));

        // A cable from the switch to the lamp is allowed.
        WiringNode lamp = circuit.Wiring.Nodes.Last();
        Assert.NotNull(circuit.Wiring.Connect(switchNode.Id, lamp.Id));
        DiagramDrawing drawing = DiagramDrawing.Of(CircuitDiagram.Build(project, catalog.Store, circuit), new DateTime(2026, 12, 3));
        Assert.Contains(drawing.Elements.OfType<DiagramPath>(), p => p.Fill == DiagramFill.White);
        Assert.DoesNotContain(drawing.Elements.OfType<DiagramPath>(), p => p.Fill == DiagramFill.Black && !p.Data.Contains(" A 3 3 ", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(100, 100, LightSide.Up)]
    [InlineData(100, 300, LightSide.Down)]
    [InlineData(40, 215, LightSide.Left)]
    [InlineData(400, 200, LightSide.Right)]
    public void Light_line_leaves_towards_the_other_end(double x, double y, LightSide expected)
    {
        var light = new WiringNode { Kind = WiringNodeKind.Point, X = 200, Y = 400 - 200 };

        // The light's circle is at (200, 220): below a box at (x, y) its line goes up, above it down, beside it sideways.
        Assert.Equal(expected, DiagramDrawing.SideOf(light, (x, y)));
    }

    [Fact]
    public void Exit_side_at_the_box_is_followed()
    {
        (double, double) box = (100, 100);

        // Right: out to the right, then down to a device below-right.
        Assert.Equal([(100.0, 100.0), (300.0, 100.0), (300.0, 200.0)],
            DiagramDrawing.Route(box, WiringNodeKind.JunctionBox, CableAxis.Any, (300, 200), WiringNodeKind.Point, CableAxis.Vertical, BoxExit.Right));

        // Right towards a device directly below: a stub to the right first.
        Assert.Equal([(100.0, 100.0), (120.0, 100.0), (120.0, 150.0), (100.0, 150.0), (100.0, 200.0)],
            DiagramDrawing.Route(box, WiringNodeKind.JunctionBox, CableAxis.Any, (100, 200), WiringNodeKind.Point, CableAxis.Vertical, BoxExit.Right));

        // Up towards a device below-right: a stub up, then across and down.
        Assert.Equal([(100.0, 100.0), (100.0, 80.0), (300.0, 80.0), (300.0, 200.0)],
            DiagramDrawing.Route(box, WiringNodeKind.JunctionBox, CableAxis.Any, (300, 200), WiringNodeKind.Point, CableAxis.Vertical, BoxExit.Up));
    }

    [Fact]
    public void Socket_above_its_box_is_fed_from_above_and_lights_point_down()
    {
        using var catalog = new TestCatalog();
        Project project = Project();
        project.Rooms[0].Combinations.Add(new Combination { Id = "k2", Location = "Wand", Fields = [new Field { InsertArticleNumber = TestCatalog.Socket, CircuitId = "c1" }] });
        Circuit circuit = project.Board.Circuits[0];
        circuit.Wiring = WiringLayout.Default(CircuitDiagram.Build(project, catalog.Store, circuit));
        WiringNode box = circuit.Wiring.Nodes.Single(n => n.Kind == WiringNodeKind.JunctionBox);
        WiringNode socket = circuit.Wiring.Nodes.Single(n => n.PointKey == "c:k2");
        socket.X = box.X + 200;
        socket.Y = box.Y - 120;
        WiringNode lamp = circuit.Wiring.Nodes.Single(n => n.PointKey == "e:e1:0");
        lamp.X = box.X + 300;
        lamp.Y = box.Y - 120;

        DiagramDrawing drawing = DiagramDrawing.Of(CircuitDiagram.Build(project, catalog.Store, circuit), new DateTime(2026, 12, 3));
        string socketSection = circuit.Wiring.Sections.Single(s => s.ToId == socket.Id).Id;

        // The cable rises straight from the box to one grid above the socket, runs across and goes down into it.
        string path = drawing.Elements.OfType<DiagramPath>().Select(p => p.Data).Single(d => d.EndsWith($"L {DiagramDrawing.N(socket.X)} {DiagramDrawing.N(socket.Y)}", StringComparison.Ordinal));
        Assert.Equal($"M {DiagramDrawing.N(box.X)} {DiagramDrawing.N(box.Y - 9)} L {DiagramDrawing.N(box.X)} {DiagramDrawing.N(socket.Y - 10)} L {DiagramDrawing.N(socket.X)} {DiagramDrawing.N(socket.Y - 10)} L {DiagramDrawing.N(socket.X)} {DiagramDrawing.N(socket.Y)}", path);
        Assert.Equal(new DiagramHit(socketSection, true), drawing.HitTest(box.X, box.Y - 60));

        // Almost above the box the cable rises beside the socket instead, with the small detour.
        socket.X = box.X + 10;
        drawing = DiagramDrawing.Of(CircuitDiagram.Build(project, catalog.Store, circuit), new DateTime(2026, 12, 3));
        path = drawing.Elements.OfType<DiagramPath>().Select(p => p.Data).Single(d => d.EndsWith($"L {DiagramDrawing.N(socket.X)} {DiagramDrawing.N(socket.Y)}", StringComparison.Ordinal));
        Assert.Contains($"L {DiagramDrawing.N(socket.X - 25)} {DiagramDrawing.N(socket.Y - 10)} L {DiagramDrawing.N(socket.X)} {DiagramDrawing.N(socket.Y - 10)} L", path, StringComparison.Ordinal);

        // The light above the box has its line downwards: a stroke below the circle.
        Assert.Contains(drawing.Elements.OfType<DiagramPath>(), p => p.Data == $"M {DiagramDrawing.N(lamp.X)} {DiagramDrawing.N(lamp.Y + 32)} L {DiagramDrawing.N(lamp.X)} {DiagramDrawing.N(lamp.Y + 40)}");
    }

    [Fact]
    public void Label_moves_along_its_cable_and_heights_are_shown()
    {
        using var catalog = new TestCatalog();
        Project project = Project();
        Circuit circuit = project.Board.Circuits[0];
        circuit.Wiring = WiringLayout.Default(CircuitDiagram.Build(project, catalog.Store, circuit));
        WiringSection section = circuit.Wiring.Sections[1];
        section.LengthM = 2;
        section.LabelAt = 0.9;
        WiringNode target = circuit.Wiring.Find(section.ToId)!;
        target.HeightCm = 105;
        circuit.Wiring.Find(section.FromId)!.HeightCm = 30;

        DiagramDrawing drawing = DiagramDrawing.Of(CircuitDiagram.Build(project, catalog.Store, circuit), new DateTime(2026, 12, 3));

        string[] texts = [.. drawing.Elements.OfType<DiagramText>().Select(t => t.Text)];
        Assert.Contains("Höhe 105 cm", texts);
        Assert.Contains("30 cm", texts);

        // At 90 % the label sits on the vertical leg down to the switch, right of the cable.
        DiagramText label = drawing.Elements.OfType<DiagramText>().Single(t => t.Text == "2 m");
        Assert.Equal(target.X + 9, label.X, 1);
        double? along = drawing.PositionOnSection(section.Id, label.X - 9, label.Y - 12);
        Assert.NotNull(along);
        Assert.Equal(0.9, along.Value, 2);
        Assert.Equal(new DiagramHit(section.Id, true, IsLabel: true), drawing.HitTest(label.X, label.Y - 6));
    }

    [Fact]
    public void Project_with_wiring_survives_saving_and_loading()
    {
        using var catalog = new TestCatalog();
        Project project = Project();
        Circuit circuit = project.Board.Circuits[0];
        circuit.Wiring = WiringLayout.Default(CircuitDiagram.Build(project, catalog.Store, circuit));
        circuit.Wiring.Sections[0].LengthM = 7;

        string json = System.Text.Json.JsonSerializer.Serialize(project, JsonFile.Options);
        Project loaded = System.Text.Json.JsonSerializer.Deserialize<Project>(json, JsonFile.Options)!;
        loaded.Normalize();

        Assert.Equal(Projects.Project.CurrentSchemaVersion, loaded.SchemaVersion);
        Assert.Equal("k1", loaded.Rooms[0].Combinations[0].Id);
        Assert.Equal(circuit.Wiring.Nodes.Select(n => (n.Id, n.Kind, n.PointKey, n.X, n.Y)), loaded.Board.Circuits[0].Wiring!.Nodes.Select(n => (n.Id, n.Kind, n.PointKey, n.X, n.Y)));
        Assert.Equal(7m, loaded.Board.Circuits[0].Wiring!.Sections[0].LengthM);
    }
}
