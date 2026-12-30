using PropertyManagement.Backend.Domain.Notes;

namespace PropertyManagement.Backend.Domain.Users.Employees;

public sealed class EmployeeNote : Note
{
  public Guid EmployeeId { get; }

  // Used by EF Core when loading from the database.
  private EmployeeNote() { }

  public EmployeeNote
  (
    Guid employeeId,
    string text,
    DateTimeOffset now,
    Guid writtenById
  ) : base(text, now, writtenById)
  {
    Guard.ThrowIfEmpty(employeeId);
    if (writtenById == employeeId) throw new ArgumentException
    (
      "An employee cannot write a note about themselves.",
      nameof(writtenById)
    );

    EmployeeId = employeeId;
  }
}
