using PropertyManagement.Backend.Domain.Users;

namespace PropertyManagement.Tests.Unit.Domain;

// Valid default values for the User part of the domain tests (users,
// credentials, employees, wages). Every shared test value lives here.
internal static class UserTestData
{
  #region String data
  public const string FirstName = "Ada";
  public const string LastName = "Lovelace";
  public const string PhoneNumber = "+1 555 0100";
  public const string Email = "ada@example.com";
  public const string EmergencyContactName = "Warren Buffet";
  public const string EmergencyContactPhoneNumber = "+1 444 0002";
  public const string PasswordHash = "Test password hash";
  public const string ResetPasswordHash = "Reset test password hash";
  public const string NoteText = "Annual review: raise approved.";
  #endregion

  #region DateOnly data
  public static readonly DateOnly DateOfBirth = new(1990, 5, 17);
  // A fixed "today", so no test depends on the clock.
  public static readonly DateOnly Today = new(2026, 12, 7);
  public static readonly DateOnly WageChangeDate = Today.AddDays(7);
  public static readonly DateOnly TerminationDate = Today.AddDays(14);
  public static readonly DateOnly RehireDate = Today.AddDays(30);
  #endregion

  #region Guid data
  public static readonly Guid SetBy = Guid.CreateVersion7();
  public static readonly Guid NoteId = Guid.CreateVersion7();

  public static readonly Guid UserId = Guid.CreateVersion7();
  public static readonly Guid HiredBy = Guid.CreateVersion7();
  public static readonly Guid ActorId = Guid.CreateVersion7();
  public static readonly Guid OtherActorId = Guid.CreateVersion7();
  #endregion

  #region EmergencyContact data
  public static readonly EmergencyContact EmergencyContact =
    new(EmergencyContactName, EmergencyContactPhoneNumber);
  public static readonly EmergencyContact OtherEmergencyContact =
    new("Charlie Munger", "+1 444 0003");
  #endregion

  #region Decimal data
  public const decimal HourlyWage = 50.00M;
  public const decimal OtherHourlyWage = 55.00M;
  #endregion

  #region DateTimeOffset data
  // A fixed moment, so no test depends on the clock.
  public static readonly DateTimeOffset Now = new
  (
    2026, 1, 1, 10, 0, 0, TimeSpan.Zero
  );
  public static readonly DateTimeOffset LockoutEnd =
    Now + UserCredential.LockoutDuration;
  public static readonly DateTimeOffset BeforeLockoutEnd =
    LockoutEnd.AddMinutes(-1);
  public static readonly DateTimeOffset AfterLockoutEnd =
    LockoutEnd.AddMinutes(1);
  #endregion
}
