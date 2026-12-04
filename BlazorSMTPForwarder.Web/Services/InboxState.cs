using BlazorSMTPForwarder.ServiceDefaults.Models;

namespace BlazorSMTPForwarder.Web.Services;

public sealed record MailboxSummary(string Folder, string Label, int Total, int Unread);

/// <summary>
/// Per-circuit inbox state shared by the sidebar and the Inbox page: the mailbox list,
/// unread counts and which mailbox is selected.
/// </summary>
public class InboxState
{
    public const string AllMailboxes = "All";

    private readonly BlobEmailService _emailService;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public InboxState(BlobEmailService emailService)
    {
        _emailService = emailService;
    }

    /// <summary>Every stored message, newest first.</summary>
    public IReadOnlyList<EmailListItem> Messages { get; private set; } = Array.Empty<EmailListItem>();
    public IReadOnlyList<MailboxSummary> Mailboxes { get; private set; } = Array.Empty<MailboxSummary>();
    public int TotalCount { get; private set; }
    public int TotalUnread { get; private set; }
    public string SelectedMailbox { get; private set; } = AllMailboxes;
    public bool IsLoaded { get; private set; }

    /// <summary>Raised after the counts change or another mailbox is selected.</summary>
    public event Action? Changed;

    public void SelectMailbox(string mailbox)
    {
        if (string.Equals(SelectedMailbox, mailbox, StringComparison.OrdinalIgnoreCase)) return;
        SelectedMailbox = mailbox;
        Changed?.Invoke();
    }

    /// <summary>Reloads every message and recomputes the mailbox list and unread counts.</summary>
    public async Task RefreshAsync(CancellationToken ct = default)
    {
        await _refreshLock.WaitAsync(ct);
        try
        {
            var messages = await _emailService.ListEmailsAsync(null, ct);
            Apply(messages);
        }
        finally
        {
            _refreshLock.Release();
        }
        Changed?.Invoke();
    }

    private void Apply(IReadOnlyList<EmailListItem> messages)
    {
        Messages = messages;
        Mailboxes = messages
            .GroupBy(m => FolderOf(m.BlobName), StringComparer.OrdinalIgnoreCase)
            .Select(g => new MailboxSummary(g.Key, LabelFor(g.Key), g.Count(), g.Count(m => !m.IsRead)))
            .OrderBy(m => m.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();
        TotalCount = messages.Count;
        TotalUnread = messages.Count(m => !m.IsRead);
        IsLoaded = true;

        if (SelectedMailbox != AllMailboxes &&
            !Mailboxes.Any(m => string.Equals(m.Folder, SelectedMailbox, StringComparison.OrdinalIgnoreCase)))
        {
            SelectedMailbox = AllMailboxes;
        }
    }

    /// <summary>The mailbox folder of a blob: "domain/user" for Domain/User/File.eml, or "user" for the old User/File.eml layout.</summary>
    public static string FolderOf(string blobName)
    {
        var parts = blobName.Split('/');
        return parts.Length >= 3 ? $"{parts[0]}/{parts[1]}" : parts.Length == 2 ? parts[0] : string.Empty;
    }

    /// <summary>Shows "domain/user" folders as an address: user@domain.</summary>
    public static string LabelFor(string folder)
    {
        var parts = folder.Split('/');
        return parts.Length == 2 ? $"{parts[1]}@{parts[0]}" : folder;
    }
}
