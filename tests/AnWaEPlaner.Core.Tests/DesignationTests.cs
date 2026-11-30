using AnWaEPlaner.Core.Projects;

namespace AnWaEPlaner.Core.Tests;

public sealed class DesignationTests
{
    [Fact]
    public void Designations_are_compared_naturally_with_empty_ones_last()
    {
        string?[] sorted = [.. new[] { "F10", "", "F2", "f1", null, "FI 2", "F2a", "Q1" }.OrderBy(d => d, Designation.Comparer)];

        Assert.Equal(["f1", "F2", "F2a", "F10", "FI 2", "Q1", "", null], sorted);
    }

    [Theory]
    [InlineData(new string[0], "LS 1")]
    [InlineData(new[] { "F3", "F12", "" }, "F13")]
    [InlineData(new[] { "-Q1", "LS 2" }, "LS 3")]
    [InlineData(new[] { "Licht" }, "LS 1")]
    public void Next_designation_continues_the_highest_number(string[] existing, string expected)
        => Assert.Equal(expected, Designation.Next(existing, "LS "));

    [Fact]
    public void Board_sorts_rcds_and_groups_the_circuits_by_rcd_then_designation()
    {
        var board = new Board
        {
            Rcds = [new RcdSlot { Id = "b", Name = "FI 2" }, new RcdSlot { Id = "a", Name = "FI 1" }],
            Circuits =
            [
                new Circuit { Id = "1", Designation = "F10", RcdId = "a" },
                new Circuit { Id = "2", Designation = "F1", RcdId = null },
                new Circuit { Id = "3", Designation = "F3", RcdId = "b" },
                new Circuit { Id = "4", Designation = "F2", RcdId = "a" },
                new Circuit { Id = "5", Designation = "", RcdId = "a" },
                new Circuit { Id = "6", Designation = "F4", RcdId = "gone" },
            ],
        };

        Assert.True(board.Sort());

        Assert.Equal(["a", "b"], board.Rcds.Select(r => r.Id));
        Assert.Equal(["4", "1", "5", "3", "2", "6"], board.Circuits.Select(c => c.Id));
        Assert.False(board.Sort());
    }

    [Fact]
    public void Loading_a_project_sorts_its_board()
    {
        var project = new Project
        {
            Board = new Board
            {
                Rcds = [new RcdSlot { Id = "a", Name = "FI 1" }],
                Circuits = [new Circuit { Id = "2", Designation = "F2", RcdId = "a" }, new Circuit { Id = "1", Designation = "F1", RcdId = "a" }],
            },
        };

        project.Normalize();

        Assert.Equal(["1", "2"], project.Board.Circuits.Select(c => c.Id));
    }

    [Theory]
    [InlineData("F3", "Küche", "F3 Küche")]
    [InlineData("", "Küche", "Küche")]
    [InlineData("F3", "", "F3")]
    [InlineData(" ", " ", "Stromkreis")]
    public void Circuit_label_joins_designation_and_name(string designation, string name, string expected)
        => Assert.Equal(expected, new Circuit { Designation = designation, Name = name }.Label);
}
