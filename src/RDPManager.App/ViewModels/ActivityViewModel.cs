using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RDPManager.Core.Launching;
using RDPManager.Core.Models;
using RDPManager.Core.Storage;

namespace RDPManager.App.ViewModels;

public enum LogLevel { Info, Warning, Error }

/// <summary>One line in the Logi tab.</summary>
public sealed record LogEntry(DateTimeOffset Time, LogLevel Level, string Source, string Message)
{
    public string TimeText => Time.ToString("HH:mm:ss");
    public string LevelText => Level switch { LogLevel.Error => "BŁĄD", LogLevel.Warning => "UWAGA", _ => "INFO" };
    public bool IsError => Level == LogLevel.Error;
    public bool IsWarning => Level == LogLevel.Warning;
    public override string ToString() => $"{Time:yyyy-MM-dd HH:mm:ss} {LevelText,-5} [{Source}] {Message}";
}

/// <summary>A row in the Historia połączeń tab.</summary>
public sealed partial class HistoryItemViewModel(HistoryEntry entry) : ObservableObject
{
    public HistoryEntry Entry { get; } = entry;

    /// <summary>True while the session started in this run of the app is still open.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DurationText), nameof(ResultText), nameof(IsFailure))]
    public partial bool IsRunning { get; set; }

    public string WhenText
    {
        get
        {
            var local = Entry.StartedAt.ToLocalTime();
            var today = DateTimeOffset.Now.Date;
            return local.Date == today ? $"dziś {local:HH:mm}"
                : local.Date == today.AddDays(-1) ? $"wczoraj {local:HH:mm}"
                : local.ToString("dd.MM.yyyy HH:mm");
        }
    }

    public string Name => Entry.Name;
    public string Address => string.IsNullOrEmpty(Entry.Username) ? Entry.Address : $"{Entry.Username} @ {Entry.Address}";

    public string DurationText => IsRunning ? "trwa…"
        : Entry.Duration is { } d ? (d.TotalHours >= 1 ? $"{(int)d.TotalHours} h {d.Minutes} min"
            : d.TotalMinutes >= 1 ? $"{(int)d.TotalMinutes} min" : $"{Math.Max(0, (int)d.TotalSeconds)} s")
        : "—";

    public string ResultText => IsRunning ? "Połączono"
        : Entry.Error is not null ? "Nie uruchomiono"
        : Entry.EndedAt is null ? "Nieznany"
        : Entry.ExitCode is null or 0 ? "Zakończono"
        : $"Błąd (kod {Entry.ExitCode})";

    public bool IsFailure => !IsRunning && (Entry.Error is not null || Entry.ExitCode is not (null or 0));

    public void Refresh() => OnPropertyChanged(string.Empty);
}

/// <summary>A client process started from this app that is still running.</summary>
public sealed record ActiveSessionViewModel(RdpSession Session, HistoryItemViewModel History)
{
    public string Name => Session.Connection.DisplayName;
    public string Address => Session.Connection.Address;
    public string StartedText => $"od {Session.StartedAt.ToLocalTime():HH:mm}";
    public string PidText => $"PID {Session.ProcessId}";
}

/// <summary>Logs, connection history and running sessions shown in the bottom panel.</summary>
public sealed partial class ActivityViewModel : ObservableObject
{
    public const int MaxLogEntries = 2000;
    private readonly HistoryStore _historyStore;

    public ActivityViewModel(HistoryStore historyStore)
    {
        _historyStore = historyStore;
        try
        {
            foreach (var e in historyStore.Load())
                History.Add(new HistoryItemViewModel(e));
        }
        catch (Exception ex)
        {
            Log(LogLevel.Error, "Historia", $"Nie udało się wczytać historii: {ex.Message}");
        }
    }

    public string HistoryFilePath => _historyStore.FilePath;

    /// <summary>Newest first.</summary>
    public ObservableCollection<LogEntry> Logs { get; } = [];

    /// <summary>Newest first.</summary>
    public ObservableCollection<HistoryItemViewModel> History { get; } = [];

    public ObservableCollection<ActiveSessionViewModel> ActiveSessions { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUnreadErrors), nameof(UnreadErrorsText))]
    public partial int UnreadErrors { get; set; }

    public bool HasUnreadErrors => UnreadErrors > 0;
    public string UnreadErrorsText => UnreadErrors == 1 ? "1 błąd" : $"{UnreadErrors} błędów";

    public bool HasLogs => Logs.Count > 0;
    public bool HasHistory => History.Count > 0;
    public bool HasActiveSessions => ActiveSessions.Count > 0;
    public string ActiveSessionsText => ActiveSessions.Count switch
    {
        0 => "Brak aktywnych sesji",
        1 => "1 aktywna sesja",
        var n when n % 10 is >= 2 and <= 4 && n % 100 is < 12 or > 14 => $"{n} aktywne sesje",
        var n => $"{n} aktywnych sesji",
    };

    public void Log(LogLevel level, string source, string message)
    {
        Logs.Insert(0, new LogEntry(DateTimeOffset.Now, level, source, message));
        while (Logs.Count > MaxLogEntries)
            Logs.RemoveAt(Logs.Count - 1);
        if (level == LogLevel.Error)
            UnreadErrors++;
        OnPropertyChanged(nameof(HasLogs));
    }

    public HistoryItemViewModel AddHistory(HistoryEntry entry, bool running)
    {
        var item = new HistoryItemViewModel(entry) { IsRunning = running };
        History.Insert(0, item);
        SaveHistory();
        return item;
    }

    public void SessionStarted(RdpSession session, HistoryItemViewModel history)
    {
        ActiveSessions.Add(new ActiveSessionViewModel(session, history));
        NotifySessions();
    }

    public void SessionEnded(RdpSession session, int? exitCode)
    {
        var active = ActiveSessions.FirstOrDefault(a => a.Session == session);
        if (active is null) return;
        ActiveSessions.Remove(active);
        active.History.Entry.EndedAt = DateTimeOffset.Now;
        active.History.Entry.ExitCode = exitCode;
        active.History.IsRunning = false;
        active.History.Refresh();
        SaveHistory();
        NotifySessions();
    }

    private void NotifySessions()
    {
        OnPropertyChanged(nameof(HasActiveSessions));
        OnPropertyChanged(nameof(ActiveSessionsText));
    }

    private void SaveHistory()
    {
        try
        {
            _historyStore.Save(History.Select(h => h.Entry));
        }
        catch (Exception ex)
        {
            Log(LogLevel.Error, "Historia", $"Nie udało się zapisać historii: {ex.Message}");
        }
        OnPropertyChanged(nameof(HasHistory));
    }

    [RelayCommand]
    private void ClearLogs()
    {
        Logs.Clear();
        UnreadErrors = 0;
        OnPropertyChanged(nameof(HasLogs));
    }

    [RelayCommand]
    private void ClearHistory()
    {
        // Keep rows of sessions that are still open.
        foreach (var item in History.Where(h => !h.IsRunning).ToList())
            History.Remove(item);
        SaveHistory();
    }

    public string LogsAsText() => string.Join(Environment.NewLine, Logs.Reverse().Select(l => l.ToString()));
}
