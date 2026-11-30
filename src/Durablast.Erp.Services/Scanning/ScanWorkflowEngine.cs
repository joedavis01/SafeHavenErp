using Durablast.Erp.Domain.Common;
using Durablast.Erp.Domain.Constants;
using Durablast.Erp.Domain.Scanning;

namespace Durablast.Erp.Services.Scanning;

/// <summary>
/// The one scan state machine shared by Bin Count, Orders and BOM scanning. Each window supplies its steps and
/// its commit action; the engine handles the command barcodes, quantity, ADD/RETURN mode, sticky values and
/// feedback. Scans are processed one at a time in arrival order. Use from the UI thread.
/// </summary>
public sealed class ScanWorkflowEngine
{
    private readonly IReadOnlyList<ScanStep> _steps;
    private readonly Func<ScanCommit, CancellationToken, Task<OperationResult>> _commitAsync;
    private readonly ScanWorkflowOptions _options;
    private readonly Dictionary<string, ScanCapture> _captures = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _gate = new(1, 1);

    public ScanWorkflowEngine(
        IReadOnlyList<ScanStep> steps,
        Func<ScanCommit, CancellationToken, Task<OperationResult>> commitAsync,
        ScanWorkflowOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(commitAsync);

        if (steps.Count == 0)
        {
            throw new ArgumentException("At least one scan step is required.", nameof(steps));
        }

        if (steps.Select(s => s.Key).Distinct(StringComparer.Ordinal).Count() != steps.Count)
        {
            throw new ArgumentException("Scan step keys must be unique.", nameof(steps));
        }

        _options = options ?? new ScanWorkflowOptions();
        if (_options.DefaultQuantity < CommandBarcodes.MinQuantity || _options.DefaultQuantity > CommandBarcodes.MaxQuantity)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Default quantity must be within the QTY command range.");
        }

        _steps = steps;
        _commitAsync = commitAsync;
        Quantity = _options.DefaultQuantity;
        Mode = _options.InitialMode;
    }

    /// <summary>Raised after every processed scan and after <see cref="Reset"/>.</summary>
    public event EventHandler? StateChanged;

    public int Quantity { get; private set; }

    public ScanMode Mode { get; private set; }

    public IReadOnlyDictionary<string, ScanCapture> Captures => _captures;

    public IReadOnlyList<ScanStep> Steps => _steps;

    /// <summary>The first step not yet captured, or null when everything is captured.</summary>
    public ScanStep? ExpectedStep => _steps.FirstOrDefault(s => !_captures.ContainsKey(s.Key));

    public bool IsReadyToCommit => ExpectedStep is null;

    /// <summary>What to tell the user to scan next.</summary>
    public string Prompt => ExpectedStep?.Prompt
        ?? (_options.CommitPolicy == CommitPolicy.OnAccept ? "Scan a QTY or ACCEPT." : string.Empty);

    public async Task<ScanOutcome> ProcessAsync(string normalizedInput, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(normalizedInput))
        {
            return new ScanOutcome(ScanFeedback.Warning, "Nothing was scanned.");
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            return await ProcessCoreAsync(ScanCommandParser.Parse(normalizedInput), cancellationToken);
        }
        finally
        {
            _gate.Release();
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Clears everything, including sticky values, quantity and mode.</summary>
    public void Reset()
    {
        _captures.Clear();
        Quantity = _options.DefaultQuantity;
        Mode = _options.InitialMode;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task<ScanOutcome> ProcessCoreAsync(ScanToken token, CancellationToken cancellationToken)
    {
        switch (token.Kind)
        {
            case ScanCommandKind.Clear:
                _captures.Clear();
                Quantity = _options.DefaultQuantity;
                return new ScanOutcome(ScanFeedback.Warning, Join("Cleared.", Prompt));

            case ScanCommandKind.InvalidQuantity:
                return new ScanOutcome(ScanFeedback.Error,
                    $"Quantity must be between {CommandBarcodes.MinQuantity} and {CommandBarcodes.MaxQuantity}. Scan another QTY barcode.");

            case ScanCommandKind.Quantity:
                Quantity = token.Quantity ?? _options.DefaultQuantity;
                return new ScanOutcome(ScanFeedback.Good, Join($"Quantity {Quantity}.", Prompt));

            case ScanCommandKind.Add:
                Mode = ScanMode.Add;
                return new ScanOutcome(ScanFeedback.Good, Join("Mode ADD.", Prompt));

            case ScanCommandKind.Return:
                Mode = ScanMode.Return;
                return new ScanOutcome(ScanFeedback.Good, Join("Mode RETURN.", Prompt));

            case ScanCommandKind.Accept:
                if (ExpectedStep is { } missing)
                {
                    return new ScanOutcome(ScanFeedback.Warning, $"{missing.Prompt} first.");
                }

                return await CommitAsync(cancellationToken);

            default:
                return await ResolveDataAsync(token.Text, cancellationToken);
        }
    }

    /// <summary>
    /// Offers the scan to the expected step first, then to the other steps, so scanning a new location while
    /// the engine waits for an item replaces the location instead of failing.
    /// </summary>
    private async Task<ScanOutcome> ResolveDataAsync(string text, CancellationToken cancellationToken)
    {
        var expected = ExpectedStep;
        var candidates = expected is null
            ? _steps
            : _steps.Where(s => !ReferenceEquals(s, expected)).Prepend(expected).ToList();

        string? firstMessage = null;
        foreach (var step in candidates)
        {
            var result = await step.ResolveAsync(text, cancellationToken);
            switch (result.Status)
            {
                case ScanStepStatus.Accepted:
                    _captures[step.Key] = new ScanCapture(text, result.Message, result.Value);
                    if (_options.CommitPolicy == CommitPolicy.OnLastStep && IsReadyToCommit)
                    {
                        return await CommitAsync(cancellationToken);
                    }

                    return new ScanOutcome(ScanFeedback.Good, Join(result.Message, Prompt));

                case ScanStepStatus.Rejected:
                    return new ScanOutcome(ScanFeedback.Error, result.Message);

                default:
                    firstMessage ??= result.Message;
                    break;
            }
        }

        return new ScanOutcome(ScanFeedback.Error, firstMessage ?? $"\"{text}\" wasn't recognised. {Prompt}".TrimEnd());
    }

    private async Task<ScanOutcome> CommitAsync(CancellationToken cancellationToken)
    {
        var commit = new ScanCommit(new Dictionary<string, ScanCapture>(_captures, StringComparer.Ordinal), Quantity, Mode);
        var result = await _commitAsync(commit, cancellationToken);

        if (!result.Succeeded)
        {
            // Keep what was scanned so the user can fix the problem or scan CLEAR.
            return new ScanOutcome(ScanFeedback.Error, result.Message);
        }

        foreach (var step in _steps)
        {
            if (!step.IsSticky)
            {
                _captures.Remove(step.Key);
            }
        }

        Quantity = _options.DefaultQuantity;
        return new ScanOutcome(ScanFeedback.Good, Join(result.Message, Prompt), Committed: true);
    }

    private static string Join(string first, string second) =>
        string.IsNullOrWhiteSpace(second) ? first : $"{first} {second}";
}
