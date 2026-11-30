using System.Collections.Concurrent;
using System.Media;
using Durablast.Erp.Domain.Scanning;
using Durablast.Erp.Services.Options;
using Durablast.Erp.Services.Sounds;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Durablast.Erp.Wpf.Infrastructure;

/// <summary>
/// Plays the workstation's good/warning/error .wav files (port of modSounds). Falls back to Windows system
/// sounds if a file is missing, so feedback never silently disappears.
/// </summary>
internal sealed class SoundService(IOptions<SoundOptions> options, ILogger<SoundService> logger) : ISoundService
{
    private readonly ConcurrentDictionary<ScanFeedback, SoundPlayer?> _players = new();

    public void Play(ScanFeedback feedback)
    {
        var settings = options.Value;
        if (!settings.Enabled || feedback == ScanFeedback.None)
        {
            return;
        }

        try
        {
            var player = _players.GetOrAdd(feedback, Load);
            if (player is not null)
            {
                player.Play();
                return;
            }

            Fallback(feedback).Play();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not play the {Feedback} sound", feedback);
        }
    }

    private SoundPlayer? Load(ScanFeedback feedback)
    {
        var settings = options.Value;
        var fileName = feedback switch
        {
            ScanFeedback.Good => settings.Good,
            ScanFeedback.Warning => settings.Warning,
            ScanFeedback.Error => settings.Error,
            _ => null,
        };

        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        var folder = string.IsNullOrWhiteSpace(settings.Folder)
            ? Path.Combine(AppContext.BaseDirectory, "Sounds")
            : settings.Folder;
        var path = Path.Combine(folder, fileName);

        if (!File.Exists(path))
        {
            logger.LogWarning("Sound file {Path} not found; using the Windows system sound", path);
            return null;
        }

        var player = new SoundPlayer(path);
        player.Load();
        return player;
    }

    private static SystemSound Fallback(ScanFeedback feedback) => feedback switch
    {
        ScanFeedback.Good => SystemSounds.Asterisk,
        ScanFeedback.Warning => SystemSounds.Exclamation,
        _ => SystemSounds.Hand,
    };
}
