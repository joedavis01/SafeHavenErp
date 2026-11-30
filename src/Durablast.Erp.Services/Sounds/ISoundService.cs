using Durablast.Erp.Domain.Scanning;

namespace Durablast.Erp.Services.Sounds;

/// <summary>Plays the good / warning / error sound for a scan. Implemented in the WPF host.</summary>
public interface ISoundService
{
    void Play(ScanFeedback feedback);
}
