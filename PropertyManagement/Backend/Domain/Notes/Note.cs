namespace PropertyManagement.Backend.Domain.Notes;

public abstract class Note : Entity
{
  public const int MaxTextLength = 2000;

  public Guid WrittenById { get; }
  public DateTimeOffset WrittenAt { get; }
  public string Text { get; } = string.Empty;

  // Used by EF Core when loading from the database.
  protected Note() { }

  protected Note(string text, DateTimeOffset now, Guid writtenById)
  {
    Guard.ThrowIfEmpty(writtenById);
    if (now.Offset != TimeSpan.Zero) throw new ArgumentException
    (
      "The moment must be in UTC (offset zero).",
      nameof(now)
    );
    ArgumentException.ThrowIfNullOrWhiteSpace(text);
    string trimmedText = text.Trim();
    if (trimmedText.Length > MaxTextLength) throw new ArgumentException
    (
      $"Maximum text length is {MaxTextLength} characters.",
      nameof(text)
    );

    WrittenById = writtenById;
    WrittenAt = now;
    Text = trimmedText;
  }
}
