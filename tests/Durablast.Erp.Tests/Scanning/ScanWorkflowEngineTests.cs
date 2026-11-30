using Durablast.Erp.Domain.Common;
using Durablast.Erp.Domain.Scanning;
using Durablast.Erp.Services.Scanning;

namespace Durablast.Erp.Tests.Scanning;

public sealed class ScanWorkflowEngineTests
{
    private readonly List<ScanCommit> _commits = [];
    private OperationResult _nextCommitResult = OperationResult.Success("Saved.");

    // Test codes: items start with "I-", locations with "Z-". "I-OLD" is an inactive item.
    private static ScanStep ItemStep => new()
    {
        Key = "Item",
        Prompt = "Scan an item",
        ResolveAsync = (code, _) => Task.FromResult(
            !code.StartsWith("I-", StringComparison.OrdinalIgnoreCase) ? ScanStepResult.NotRecognized($"Item {code} wasn't found.")
            : code == "I-OLD" ? ScanStepResult.Rejected($"Item {code} is inactive.")
            : ScanStepResult.Accepted(code, $"Item {code}.")),
    };

    private static ScanStep LocationStep => new()
    {
        Key = "Location",
        Prompt = "Scan a location",
        IsSticky = true,
        ResolveAsync = (code, _) => Task.FromResult(
            code.StartsWith("Z-", StringComparison.OrdinalIgnoreCase)
                ? ScanStepResult.Accepted(code, $"Location {code}.")
                : ScanStepResult.NotRecognized($"Location {code} wasn't found.")),
    };

    private ScanWorkflowEngine BinCountEngine() =>
        new([ItemStep, LocationStep], CommitAsync, new ScanWorkflowOptions { CommitPolicy = CommitPolicy.OnAccept });

    private ScanWorkflowEngine BomEngine() =>
        new([ItemStep], CommitAsync, new ScanWorkflowOptions { CommitPolicy = CommitPolicy.OnLastStep });

    private Task<OperationResult> CommitAsync(ScanCommit commit, CancellationToken cancellationToken)
    {
        _commits.Add(commit);
        return Task.FromResult(_nextCommitResult);
    }

    [Fact]
    public async Task Bin_count_flow_commits_on_accept_with_scanned_quantity()
    {
        var engine = BinCountEngine();

        Assert.Equal(ScanFeedback.Good, (await engine.ProcessAsync("I-100")).Feedback);
        Assert.Equal("Scan a location", engine.Prompt);
        Assert.Equal(ScanFeedback.Good, (await engine.ProcessAsync("Z-01-02-03-B00")).Feedback);
        Assert.True(engine.IsReadyToCommit);
        await engine.ProcessAsync("QTY5");
        var outcome = await engine.ProcessAsync("ACCEPT");

        Assert.True(outcome.Committed);
        var commit = Assert.Single(_commits);
        Assert.Equal(5, commit.Quantity);
        Assert.Equal("I-100", commit.Captures["Item"].ScannedText);
        Assert.Equal("Z-01-02-03-B00", commit.Captures["Location"].ScannedText);
    }

    [Fact]
    public async Task After_commit_location_stays_item_clears_and_quantity_resets()
    {
        var engine = BinCountEngine();
        await engine.ProcessAsync("I-100");
        await engine.ProcessAsync("Z-01");
        await engine.ProcessAsync("QTY7");
        await engine.ProcessAsync("SAVE");

        Assert.Equal(1, engine.Quantity);
        Assert.False(engine.Captures.ContainsKey("Item"));
        Assert.Equal("Z-01", engine.Captures["Location"].ScannedText);
        Assert.Equal("Scan an item", engine.Prompt);

        await engine.ProcessAsync("I-200");
        await engine.ProcessAsync("ACCEPT");

        Assert.Equal(2, _commits.Count);
        Assert.Equal("Z-01", _commits[1].Captures["Location"].ScannedText);
    }

    [Fact]
    public async Task Accept_before_all_steps_warns_and_does_not_commit()
    {
        var engine = BinCountEngine();
        await engine.ProcessAsync("I-100");

        var outcome = await engine.ProcessAsync("ACCEPT");

        Assert.Equal(ScanFeedback.Warning, outcome.Feedback);
        Assert.Equal("Scan a location first.", outcome.Message);
        Assert.Empty(_commits);
    }

    [Fact]
    public async Task Location_scanned_while_item_is_expected_goes_to_location()
    {
        var engine = BinCountEngine();

        var outcome = await engine.ProcessAsync("Z-05");

        Assert.Equal(ScanFeedback.Good, outcome.Feedback);
        Assert.Equal("Z-05", engine.Captures["Location"].ScannedText);
        Assert.Equal("Scan an item", engine.Prompt);
    }

    [Fact]
    public async Task Scanning_another_location_replaces_the_sticky_location()
    {
        var engine = BinCountEngine();
        await engine.ProcessAsync("Z-01");
        await engine.ProcessAsync("I-100");

        await engine.ProcessAsync("Z-02");

        Assert.Equal("Z-02", engine.Captures["Location"].ScannedText);
        Assert.Equal("I-100", engine.Captures["Item"].ScannedText);
    }

    [Fact]
    public async Task Clear_removes_everything_including_sticky_values()
    {
        var engine = BinCountEngine();
        await engine.ProcessAsync("Z-01");
        await engine.ProcessAsync("I-100");
        await engine.ProcessAsync("QTY9");

        var outcome = await engine.ProcessAsync("CLEAR");

        Assert.Equal(ScanFeedback.Warning, outcome.Feedback);
        Assert.Empty(engine.Captures);
        Assert.Equal(1, engine.Quantity);
    }

    [Fact]
    public async Task Unrecognised_code_reports_the_expected_steps_message()
    {
        var engine = BinCountEngine();

        var outcome = await engine.ProcessAsync("NOPE");

        Assert.Equal(ScanFeedback.Error, outcome.Feedback);
        Assert.Equal("Item NOPE wasn't found.", outcome.Message);
        Assert.Empty(engine.Captures);
    }

    [Fact]
    public async Task Rejected_code_is_an_error_and_is_not_captured()
    {
        var engine = BinCountEngine();

        var outcome = await engine.ProcessAsync("I-OLD");

        Assert.Equal(ScanFeedback.Error, outcome.Feedback);
        Assert.Equal("Item I-OLD is inactive.", outcome.Message);
        Assert.Empty(engine.Captures);
    }

    [Fact]
    public async Task Failed_commit_keeps_the_captures()
    {
        var engine = BinCountEngine();
        _nextCommitResult = OperationResult.Failure("Location Z-01 is full.");
        await engine.ProcessAsync("I-100");
        await engine.ProcessAsync("Z-01");

        var outcome = await engine.ProcessAsync("ACCEPT");

        Assert.Equal(ScanFeedback.Error, outcome.Feedback);
        Assert.Equal("Location Z-01 is full.", outcome.Message);
        Assert.False(outcome.Committed);
        Assert.Equal(2, engine.Captures.Count);
    }

    [Fact]
    public async Task Invalid_quantity_is_an_error_and_keeps_the_current_quantity()
    {
        var engine = BinCountEngine();
        await engine.ProcessAsync("QTY4");

        var outcome = await engine.ProcessAsync("QTY5000");

        Assert.Equal(ScanFeedback.Error, outcome.Feedback);
        Assert.Equal(4, engine.Quantity);
    }

    [Fact]
    public async Task Bom_assign_commits_on_one_scan_with_default_quantity()
    {
        var engine = BomEngine();

        var outcome = await engine.ProcessAsync("I-100");

        Assert.True(outcome.Committed);
        var commit = Assert.Single(_commits);
        Assert.Equal(1, commit.Quantity);
        Assert.Equal(ScanMode.Add, commit.Mode);
    }

    [Fact]
    public async Task Bom_quantity_and_return_mode_apply_to_the_next_scan_only_for_quantity()
    {
        var engine = BomEngine();
        await engine.ProcessAsync("RETURN");
        await engine.ProcessAsync("QTY3");

        await engine.ProcessAsync("I-100");
        await engine.ProcessAsync("I-200");

        Assert.Equal(3, _commits[0].Quantity);
        Assert.Equal(ScanMode.Return, _commits[0].Mode);
        Assert.Equal(1, _commits[1].Quantity);
        Assert.Equal(ScanMode.Return, _commits[1].Mode); // mode is visible on screen and stays until changed
    }

    [Fact]
    public async Task Empty_input_is_a_warning()
    {
        var outcome = await BinCountEngine().ProcessAsync("  ");

        Assert.Equal(ScanFeedback.Warning, outcome.Feedback);
    }

    [Fact]
    public void Duplicate_step_keys_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => new ScanWorkflowEngine([ItemStep, ItemStep], CommitAsync));
    }

    [Fact]
    public async Task State_changed_is_raised_after_each_scan()
    {
        var engine = BinCountEngine();
        var raised = 0;
        engine.StateChanged += (_, _) => raised++;

        await engine.ProcessAsync("I-100");
        await engine.ProcessAsync("QTY2");

        Assert.Equal(2, raised);
    }
}
