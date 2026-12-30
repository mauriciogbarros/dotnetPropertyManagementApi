using PropertyManagement.Backend.Domain.Notes;
using PropertyManagement.Backend.Domain.Users.Employees;

namespace PropertyManagement.Tests.Unit.Domain.Users.Employees;

// Note is abstract, so its shared rules are tested through EmployeeNote.
public class EmployeeNoteTests
{
  private static EmployeeNote CreateNote
  (
    Guid? employeeId = null,
    string text = UserTestData.NoteText,
    DateTimeOffset? now = null,
    Guid? writtenById = null
  ) => new
  (
    employeeId ?? UserTestData.UserId,
    text,
    now ?? UserTestData.Now,
    writtenById ?? UserTestData.ActorId
  );

  [Fact]
  public void Constructor_WithValidData_SetsProperties()
  {
    EmployeeNote note = CreateNote();

    Assert.NotEqual(Guid.Empty, note.Id);
    Assert.Equal(UserTestData.UserId, note.EmployeeId);
    Assert.Equal(UserTestData.NoteText, note.Text);
    Assert.Equal(UserTestData.Now, note.WrittenAt);
    Assert.Equal(UserTestData.ActorId, note.WrittenById);
  }

  [Fact]
  public void Constructor_TrimsText()
  {
    EmployeeNote note = CreateNote(text: $"  {UserTestData.NoteText}  ");

    Assert.Equal(UserTestData.NoteText, note.Text);
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Constructor_WithMissingText_Throws(string? text)
  {
    ArgumentException exception = Assert.ThrowsAny<ArgumentException>
    (
      () => CreateNote(text: text!)
    );
    Assert.Equal("text", exception.ParamName);
  }

  [Fact]
  public void Constructor_WithTextAtMaxLength_IsAccepted()
  {
    string text = new('a', Note.MaxTextLength);

    EmployeeNote note = CreateNote(text: text);

    Assert.Equal(text, note.Text);
  }

  [Fact]
  public void Constructor_WithTextOverMaxLength_Throws()
  {
    ArgumentException exception = Assert.Throws<ArgumentException>
    (
      () => CreateNote(text: new string('a', Note.MaxTextLength + 1))
    );
    Assert.Equal("text", exception.ParamName);
  }

  [Fact]
  public void Constructor_WithMaxLengthTextAndSurroundingSpaces_IsAccepted()
  {
    string text = new('a', Note.MaxTextLength);

    EmployeeNote note = CreateNote(text: $"  {text}  ");

    Assert.Equal(text, note.Text);
  }

  [Fact]
  public void Constructor_WithEmptyEmployeeId_Throws()
  {
    ArgumentException exception = Assert.Throws<ArgumentException>
    (
      () => CreateNote(employeeId: Guid.Empty)
    );
    Assert.Equal("employeeId", exception.ParamName);
  }

  [Fact]
  public void Constructor_WithEmptyWrittenById_Throws()
  {
    ArgumentException exception = Assert.Throws<ArgumentException>
    (
      () => CreateNote(writtenById: Guid.Empty)
    );
    Assert.Equal("writtenById", exception.ParamName);
  }

  [Fact]
  public void Constructor_WrittenByTheEmployee_Throws()
  {
    ArgumentException exception = Assert.Throws<ArgumentException>
    (
      () => CreateNote
      (
        employeeId: UserTestData.UserId,
        writtenById: UserTestData.UserId
      )
    );
    Assert.Equal("writtenById", exception.ParamName);
  }

  [Fact]
  public void Constructor_WithNonUtcNow_Throws()
  {
    DateTimeOffset nonUtcNow = new
    (
      2026, 1, 1, 5, 0, 0, TimeSpan.FromHours(-5)
    );

    ArgumentException exception = Assert.Throws<ArgumentException>
    (
      () => CreateNote(now: nonUtcNow)
    );
    Assert.Equal("now", exception.ParamName);
  }
}
