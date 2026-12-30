using PropertyManagement.Backend.Domain.Users;
using PropertyManagement.Backend.Domain.Users.Employees;

namespace PropertyManagement.Tests.Unit.Domain.Users.Employees;

public class EmployeeTests
{
  #region Create
  private static TestEmployee CreateEmployee
  (
    string firstName = UserTestData.FirstName,
    Guid? hiredBy = null,
    DateOnly? hireDate = null,
    EmergencyContact? emergencyContact = null
  ) => new
  (
    firstName,
    UserTestData.LastName,
    UserTestData.PhoneNumber,
    UserTestData.Email,
    UserTestData.DateOfBirth,
    UserTestData.Today,
    hiredBy ?? UserTestData.HiredBy,
    hireDate,
    UserTestData.HourlyWage,
    emergencyContact ?? UserTestData.EmergencyContact
  );

  private static TestEmployee CreatePendingTerminationEmployee
  (
    DateOnly? terminationDate = null
  )
  {
    TestEmployee employee = CreateEmployee();
    employee.InitiateTermination
    (
      terminationDate ?? UserTestData.TerminationDate,
      UserTestData.Today,
      UserTestData.ActorId
    );
    return employee;
  }

  private static TestEmployee CreateTerminatedEmployee()
  {
    TestEmployee employee = CreatePendingTerminationEmployee
    (
      UserTestData.Today
    );
    employee.CallFinalizeTerminationCore
    (
      UserTestData.Today, UserTestData.ActorId
    );
    return employee;
  }
  #endregion

  #region Assertion helpers
  private static void AssertActiveWithoutTermination(Employee employee)
  {
    Assert.Equal(EmploymentStatus.Active, employee.Status);
    Assert.True(employee.IsActive);
    Assert.Null(employee.TerminationDate);
    Assert.Null(employee.TerminatedBy);
  }

  private static void AssertPendingTermination
  (
    Employee employee,
    DateOnly terminationDate
  )
  {
    Assert.Equal(EmploymentStatus.PendingTermination, employee.Status);
    Assert.True(employee.IsActive);
    Assert.Equal(terminationDate, employee.TerminationDate);
    Assert.Equal(UserTestData.ActorId, employee.TerminatedBy);
  }

  // Matches CreateTerminatedEmployee: terminated on UserTestData.Today by UserTestData.ActorId.
  private static void AssertTerminated
  (
    Employee employee,
    DateOnly? terminationDate = null
  )
  {
    Assert.Equal(EmploymentStatus.Terminated, employee.Status);
    Assert.False(employee.IsActive);
    Assert.Equal
    (
      terminationDate ?? UserTestData.Today,
      employee.TerminationDate
    );
    Assert.Equal(UserTestData.ActorId, employee.TerminatedBy);
  }

  private static void AssertOnlyInitialWage(Employee employee)
  {
    Assert.Single(employee.WageHistory);
    Assert.Equal
    (
      new Wage
      (
        UserTestData.HourlyWage,
        UserTestData.Today,
        null,
        UserTestData.HiredBy,
        null
      ),
      employee.GetWageOn(UserTestData.Today)
    );
  }

  // Hired on Today at HourlyWage, with OtherHourlyWage scheduled from
  // WageChangeDate.
  private static TestEmployee CreateEmployeeWithScheduledWage()
  {
    TestEmployee employee = CreateEmployee();
    employee.ChangeWage
    (
      UserTestData.OtherHourlyWage,
      UserTestData.WageChangeDate,
      UserTestData.Today,
      UserTestData.ActorId,
      UserTestData.NoteId
    );
    return employee;
  }

  private static void AssertScheduledWageOpen(Employee employee)
  {
    Assert.Equal(2, employee.WageHistory.Count);
    Assert.Equal
    (
      new Wage
      (
        UserTestData.HourlyWage,
        UserTestData.Today,
        UserTestData.WageChangeDate.AddDays(-1),
        UserTestData.HiredBy,
        null
      ),
      employee.GetWageOn(UserTestData.Today)
    );
    Assert.Equal
    (
      new Wage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.WageChangeDate,
        null,
        UserTestData.ActorId,
        UserTestData.NoteId
      ),
      employee.GetWageOn(UserTestData.WageChangeDate)
    );
  }
  #endregion

  [Fact]
  public void Constructor_WithValidData_SetsAllProperties()
  {
    DateOnly hireDate = UserTestData.Today.AddDays(7);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);

    Assert.Equal(UserTestData.FirstName, employee.FirstName);
    Assert.Equal(UserTestData.HiredBy, employee.HiredBy);
    Assert.Equal(hireDate, employee.HireDate);
    Assert.Equal(UserTestData.EmergencyContact, employee.EmergencyContact);
    AssertActiveWithoutTermination(employee);
    Assert.Equal
    (
      UserTestData.HourlyWage, employee.GetWageOn(hireDate)?.HourlyWage
    );
  }

  [Fact]
  public void Constructor_WithoutHireDate_UsesToday()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Equal(UserTestData.Today, employee.HireDate);
  }

  [Fact]
  public void Constructor_WithHireDateToday_IsAccepted()
  {
    TestEmployee employee = CreateEmployee(hireDate: UserTestData.Today);

    Assert.Equal(UserTestData.Today, employee.HireDate);
  }

  [Fact]
  public void Constructor_WithHireDateYesterday_Throws()
    => Assert.Throws<ArgumentException>
    (
      () => CreateEmployee(hireDate: UserTestData.Today.AddDays(-1))
    );

  [Fact]
  public void Constructor_WithEmptyHiredBy_Throws()
    => Assert.Throws<ArgumentException>
    (
      () => CreateEmployee(hiredBy: Guid.Empty)
    );

  [Fact]
  public void Constructor_WithNullEmergencyContact_Throws()
    => Assert.Throws<ArgumentNullException>
    (
      () => new TestEmployee
      (
        UserTestData.FirstName,
        UserTestData.LastName,
        UserTestData.PhoneNumber,
        UserTestData.Email,
        UserTestData.DateOfBirth,
        UserTestData.Today,
        UserTestData.HiredBy,
        null,
        UserTestData.HourlyWage,
        null!
      )
    );

  [Fact]
  public void Constructor_WithValidData_CreatesOpenFirstWageFromHireDate()
  {
    DateOnly hireDate = UserTestData.Today.AddDays(7);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);

    Wage wage = Assert.Single(employee.WageHistory);
    Assert.Equal
    (
      new Wage(UserTestData.HourlyWage, hireDate, null, UserTestData.HiredBy, null),
      wage
    );
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Constructor_WithBlankFirstName_Throws
  (
    string? firstName
  ) => Assert.ThrowsAny<ArgumentException>
  (
    () => CreateEmployee(firstName: firstName!)
  );

  [Fact]
  public void UpdateEmergencyContact_WithValidEmergencyContact_UpdatesCorrectly()
  {
    TestEmployee employee = CreateEmployee();
    employee.UpdateEmergencyContact(UserTestData.OtherEmergencyContact);

    Assert.Equal(UserTestData.OtherEmergencyContact, employee.EmergencyContact);
  }

  [Fact]
  public void UpdateEmergencyContact_WithNull_ThrowsAndKeepsPreviousContact()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<ArgumentNullException>
    (
      () => employee.UpdateEmergencyContact(null!)
    );
    Assert.Equal(UserTestData.EmergencyContact, employee.EmergencyContact);
  }

  [Fact]
  public void UpdateEmergencyContact_WhenInactive_ThrowsAndKeepsPreviousContact()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.UpdateEmergencyContact(UserTestData.OtherEmergencyContact)
    );
    Assert.Equal(UserTestData.EmergencyContact, employee.EmergencyContact);
  }

  [Fact]
  public void GetWageOn_OnFirstDay_ReturnsWage()
  {
    TestEmployee employee = CreateEmployee(hireDate: UserTestData.Today);

    Assert.Equal
    (
      UserTestData.HourlyWage,
      employee.GetWageOn(UserTestData.Today)?.HourlyWage
    );
  }

  [Fact]
  public void GetWageOn_InsidePeriod_ReturnsWage()
  {
    TestEmployee employee = CreateEmployee(hireDate: UserTestData.Today);

    Assert.Equal
    (
      UserTestData.HourlyWage,
      employee.GetWageOn(UserTestData.Today.AddDays(1))?.HourlyWage
    );
  }

  [Fact]
  public void GetWageOn_OnLastDay_ReturnsWage()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore
    (
      UserTestData.TerminationDate, UserTestData.ActorId
    );

    Assert.Equal
    (
      UserTestData.HourlyWage,
      employee.GetWageOn(UserTestData.TerminationDate)?.HourlyWage
    );
  }

  [Fact]
  public void GetWageOn_DayAfterClose_ReturnsNull()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore
    (
      UserTestData.TerminationDate, UserTestData.ActorId
    );

    Assert.Null(employee.GetWageOn(UserTestData.TerminationDate.AddDays(1)));
  }

  // Uses a closed wage: an open wage would hide a precedence bug in GetWageOn.
  [Fact]
  public void GetWageOn_DayBeforeHire_ReturnsNull()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Null(employee.GetWageOn(employee.HireDate.AddDays(-1)));
  }

  [Fact]
  public void GetWageOn_GapBetweenTerminationAndRehire_ReturnsNull()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore
    (
      UserTestData.TerminationDate, UserTestData.ActorId
    );
    employee.Rehire
    (
      UserTestData.RehireDate,
      UserTestData.ActorId,
      UserTestData.RehireDate,
      UserTestData.OtherHourlyWage
    );

    Assert.Null
    (
      employee.GetWageOn(UserTestData.TerminationDate.AddDays(1))
    );
    Assert.Null(employee.GetWageOn(UserTestData.RehireDate.AddDays(-1)));
  }

  [Fact]
  public void InitiateTermination_WithFutureDate_SetsPendingTermination()
  {
    TestEmployee employee = CreateEmployee();
    employee.InitiateTermination(UserTestData.TerminationDate, UserTestData.Today, UserTestData.ActorId);

    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WithToday_IsAccepted()
  {
    TestEmployee employee = CreateEmployee();
    employee.InitiateTermination(UserTestData.Today, UserTestData.Today, UserTestData.ActorId);

    Assert.Equal(UserTestData.Today, employee.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WithDateBeforeToday_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.InitiateTermination
      (
        UserTestData.Today.AddDays(-1),
        UserTestData.Today,
        UserTestData.ActorId
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void InitiateTermination_WithDateBeforeHireDate_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee(hireDate: UserTestData.Today.AddDays(10));

    Assert.Throws<ArgumentException>
    (
      () => employee.InitiateTermination
      (
        UserTestData.Today.AddDays(9),
        UserTestData.Today,
        UserTestData.ActorId
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void InitiateTermination_WithDateOnHireDate_IsAccepted()
  {
    DateOnly hireDate = UserTestData.Today.AddDays(10);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);
    employee.InitiateTermination(hireDate, UserTestData.Today, UserTestData.ActorId);

    Assert.Equal(hireDate, employee.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WhenPendingTermination_ThrowsAndKeepsDate()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.InitiateTermination
      (
        UserTestData.Today.AddDays(20),
        UserTestData.Today,
        UserTestData.OtherActorId
      )
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void InitiateTermination_WhenTerminated_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.InitiateTermination
      (
        UserTestData.TerminationDate,
        UserTestData.Today,
        UserTestData.OtherActorId
      )
    );
    AssertTerminated(employee);
  }

  [Fact]
  public void InitiateTermination_WithEmptyActor_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.InitiateTermination
      (
        UserTestData.TerminationDate,
        UserTestData.Today,
        Guid.Empty
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void InitiateTermination_BySelf_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.InitiateTermination
      (
        UserTestData.TerminationDate,
        UserTestData.Today,
        employee.Id
      )
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void InitiateTermination_BeforeScheduledWageStart_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployeeWithScheduledWage();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.InitiateTermination
      (
        UserTestData.WageChangeDate.AddDays(-1),
        UserTestData.Today,
        UserTestData.ActorId
      )
    );
    AssertActiveWithoutTermination(employee);
    AssertScheduledWageOpen(employee);
  }

  [Fact]
  public void InitiateTermination_OnScheduledWageStart_IsAccepted()
  {
    TestEmployee employee = CreateEmployeeWithScheduledWage();

    employee.InitiateTermination
    (
      UserTestData.WageChangeDate,
      UserTestData.Today,
      UserTestData.ActorId
    );

    AssertPendingTermination(employee, UserTestData.WageChangeDate);
  }

  [Fact]
  public void CancelTermination_WhenPendingTermination_RestoresActive()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CancelTermination(UserTestData.ActorId);

    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void CancelTermination_WhenActive_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination(UserTestData.ActorId)
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void CancelTermination_WhenTerminated_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination(UserTestData.ActorId)
    );
    AssertTerminated(employee);
  }

  [Fact]
  public void CancelTermination_WithEmptyActor_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.CancelTermination(Guid.Empty)
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void CancelTermination_BySelf_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelTermination(employee.Id)
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_WhenPendingTermination_TerminatesAndDeactivates()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(UserTestData.Today);
    employee.CallFinalizeTerminationCore(UserTestData.Today, UserTestData.ActorId);

    AssertTerminated(employee);
  }

  [Fact]
  public void FinalizeTermination_BeforeTerminationDate_MovesDateToToday()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore(UserTestData.Today, UserTestData.ActorId);

    Assert.Equal(UserTestData.Today, employee.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_AfterTerminationDate_KeepsDate()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(UserTestData.Today);
    employee.CallFinalizeTerminationCore(UserTestData.Today.AddDays(3), UserTestData.ActorId);

    Assert.Equal(UserTestData.Today, employee.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_WhenActive_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(UserTestData.Today, UserTestData.ActorId)
    );
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void FinalizeTermination_WhenTerminated_Throws()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(UserTestData.Today, UserTestData.ActorId)
    );
    AssertTerminated(employee);
  }

  [Fact]
  public void FinalizeTermination_WithEmptyActor_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.CallFinalizeTerminationCore(UserTestData.Today, Guid.Empty)
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_BySelf_Throws()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(UserTestData.Today, employee.Id)
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void FinalizeTermination_OnTerminationDate_ClosesWageOnTerminationDate()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore
    (
      UserTestData.TerminationDate, UserTestData.ActorId
    );

    Wage wage = Assert.Single(employee.WageHistory);
    Assert.Equal(UserTestData.TerminationDate, wage.EffectiveTo);
  }

  [Fact]
  public void FinalizeTermination_BeforeTerminationDate_ClosesWageOnToday()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();
    employee.CallFinalizeTerminationCore(UserTestData.Today, UserTestData.ActorId);

    Wage wage = Assert.Single(employee.WageHistory);
    Assert.Equal(UserTestData.Today, wage.EffectiveTo);
  }

  [Fact]
  public void FinalizeTermination_AfterTerminationDate_ClosesWageOnTerminationDate()
  {
    TestEmployee employee = CreatePendingTerminationEmployee(UserTestData.Today);
    employee.CallFinalizeTerminationCore
    (
      UserTestData.Today.AddDays(3), UserTestData.ActorId
    );

    Wage wage = Assert.Single(employee.WageHistory);
    Assert.Equal(UserTestData.Today, wage.EffectiveTo);
  }

  [Fact]
  public void FinalizeTermination_BeforeHireDate_ThrowsAndKeepsWageOpen()
  {
    DateOnly hireDate = UserTestData.Today.AddDays(10);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);
    employee.InitiateTermination
    (
      hireDate, UserTestData.Today, UserTestData.ActorId
    );

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore(UserTestData.Today, UserTestData.ActorId)
    );
    AssertPendingTermination(employee, hireDate);
    Wage wage = Assert.Single(employee.WageHistory);
    Assert.Null(wage.EffectiveTo);
  }

  [Fact]
  public void FinalizeTermination_AfterWageChange_ClosesNewWage()
  {
    TestEmployee employee = CreateEmployee();
    employee.ChangeWage
    (
      UserTestData.OtherHourlyWage,
      UserTestData.WageChangeDate,
      UserTestData.Today,
      UserTestData.ActorId,
      UserTestData.NoteId
    );
    employee.InitiateTermination
    (
      UserTestData.TerminationDate,
      UserTestData.Today,
      UserTestData.ActorId
    );
    employee.CallFinalizeTerminationCore
    (
      UserTestData.TerminationDate, UserTestData.ActorId
    );

    Assert.Equal(2, employee.WageHistory.Count);
    Assert.Equal
    (
      new Wage
      (
        UserTestData.HourlyWage,
        UserTestData.Today,
        UserTestData.WageChangeDate.AddDays(-1),
        UserTestData.HiredBy,
        null
      ),
      employee.GetWageOn(UserTestData.Today)
    );
    Assert.Equal
    (
      new Wage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.WageChangeDate,
        UserTestData.TerminationDate,
        UserTestData.ActorId,
        UserTestData.NoteId
      ),
      employee.GetWageOn(UserTestData.TerminationDate)
    );
  }

  [Fact]
  public void FinalizeTermination_EarlyBeforeScheduledWageStart_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateEmployeeWithScheduledWage();
    employee.InitiateTermination
    (
      UserTestData.TerminationDate,
      UserTestData.Today,
      UserTestData.ActorId
    );

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CallFinalizeTerminationCore
      (
        UserTestData.WageChangeDate.AddDays(-1),
        UserTestData.ActorId
      )
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
    AssertScheduledWageOpen(employee);
  }

  [Fact]
  public void FinalizeTermination_EarlyOnScheduledWageStart_ClosesScheduledWage()
  {
    TestEmployee employee = CreateEmployeeWithScheduledWage();
    employee.InitiateTermination
    (
      UserTestData.TerminationDate,
      UserTestData.Today,
      UserTestData.ActorId
    );

    employee.CallFinalizeTerminationCore
    (
      UserTestData.WageChangeDate,
      UserTestData.ActorId
    );

    AssertTerminated(employee, UserTestData.WageChangeDate);
    Assert.Equal(2, employee.WageHistory.Count);
    Assert.Equal
    (
      new Wage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.WageChangeDate,
        UserTestData.WageChangeDate,
        UserTestData.ActorId,
        UserTestData.NoteId
      ),
      employee.GetWageOn(UserTestData.WageChangeDate)
    );
  }

  [Fact]
  public void FinalizeTermination_EarlyAfterScheduledWageStart_ClosesScheduledWageOnToday()
  {
    TestEmployee employee = CreateEmployeeWithScheduledWage();
    employee.InitiateTermination
    (
      UserTestData.TerminationDate,
      UserTestData.Today,
      UserTestData.ActorId
    );
    DateOnly today = UserTestData.WageChangeDate.AddDays(2);

    employee.CallFinalizeTerminationCore(today, UserTestData.ActorId);

    AssertTerminated(employee, today);
    Assert.Equal(2, employee.WageHistory.Count);
    Assert.Equal
    (
      new Wage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.WageChangeDate,
        today,
        UserTestData.ActorId,
        UserTestData.NoteId
      ),
      employee.GetWageOn(today)
    );
  }

  [Fact]
  public void Rehire_WhenTerminated_ReactivatesWithNewHireData()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    DateOnly newHireDate = UserTestData.Today.AddDays(7);
    employee.Rehire
    (
      newHireDate,
      UserTestData.OtherActorId,
      UserTestData.Today,
      UserTestData.HourlyWage
    );

    Assert.Equal(newHireDate, employee.HireDate);
    Assert.Equal(UserTestData.OtherActorId, employee.HiredBy);
    AssertActiveWithoutTermination(employee);
  }

  [Fact]
  public void Rehire_WithHireDateToday_IsAccepted()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    employee.Rehire
    (
      UserTestData.RehireDate,
      UserTestData.OtherActorId,
      UserTestData.RehireDate,
      UserTestData.HourlyWage
    );

    Assert.Equal(UserTestData.RehireDate, employee.HireDate);
  }

  [Fact]
  public void Rehire_WithHireDateBeforeToday_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.Rehire
      (
        UserTestData.RehireDate.AddDays(-1),
        UserTestData.OtherActorId,
        UserTestData.RehireDate,
        UserTestData.HourlyWage
      )
    );
    AssertTerminated(employee);
    Assert.Equal(UserTestData.Today, employee.HireDate);
    Assert.Equal(UserTestData.HiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WithEmptyHiredBy_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.Rehire
      (
        UserTestData.Today,
        Guid.Empty,
        UserTestData.Today,
        UserTestData.HourlyWage
      )
    );
    AssertTerminated(employee);
    Assert.Equal(UserTestData.HiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WhenActive_Throws()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.Rehire
      (
        UserTestData.Today,
        UserTestData.OtherActorId,
        UserTestData.Today,
        UserTestData.HourlyWage
      )
    );
    AssertActiveWithoutTermination(employee);
    Assert.Equal(UserTestData.HiredBy, employee.HiredBy);
  }

  [Fact]
  public void Rehire_WhenPendingTermination_ThrowsAndKeepsState()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.Rehire
      (
        UserTestData.Today,
        UserTestData.OtherActorId,
        UserTestData.Today,
        UserTestData.HourlyWage
      )
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void Rehire_WhenTerminated_AddsOpenWageFromRehireDate()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    employee.Rehire
    (
      UserTestData.RehireDate,
      UserTestData.OtherActorId,
      UserTestData.RehireDate,
      UserTestData.OtherHourlyWage
    );

    Assert.Equal(2, employee.WageHistory.Count);
    Assert.Equal
    (
      new Wage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.RehireDate,
        null,
        UserTestData.OtherActorId,
        null
      ),
      employee.GetWageOn(UserTestData.RehireDate)
    );
  }

  [Fact]
  public void Rehire_WhenTerminated_KeepsPreviousWageClosed()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    employee.Rehire
    (
      UserTestData.RehireDate,
      UserTestData.OtherActorId,
      UserTestData.RehireDate,
      UserTestData.OtherHourlyWage
    );

    Assert.Equal
    (
      new Wage
      (
        UserTestData.HourlyWage,
        UserTestData.Today,
        UserTestData.Today,
        UserTestData.HiredBy,
        null
      ),
      employee.GetWageOn(UserTestData.Today)
    );
  }

  [Fact]
  public void Rehire_OnTerminationDate_ThrowsAndAddsNoWage()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.Rehire
      (
        UserTestData.Today,
        UserTestData.OtherActorId,
        UserTestData.Today,
        UserTestData.OtherHourlyWage
      )
    );
    AssertTerminated(employee);
    Wage wage = Assert.Single(employee.WageHistory);
    Assert.Equal(UserTestData.Today, wage.EffectiveTo);
  }

  [Fact]
  public void ChangeWage_WithValidData_ClosesOldWageAndAddsNewWage()
  {
    TestEmployee employee = CreateEmployee();
    employee.ChangeWage
    (
      UserTestData.OtherHourlyWage,
      UserTestData.WageChangeDate,
      UserTestData.Today,
      UserTestData.ActorId,
      UserTestData.NoteId
    );

    Assert.Equal(2, employee.WageHistory.Count);
    Assert.Equal
    (
      new Wage
      (
        UserTestData.HourlyWage,
        UserTestData.Today,
        UserTestData.WageChangeDate.AddDays(-1),
        UserTestData.HiredBy,
        null
      ),
      employee.GetWageOn(UserTestData.Today)
    );
    Assert.Equal
    (
      new Wage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.WageChangeDate,
        null,
        UserTestData.ActorId,
        UserTestData.NoteId
      ),
      employee.GetWageOn(UserTestData.WageChangeDate)
    );
  }

  [Fact]
  public void ChangeWage_EffectiveToday_IsAccepted()
  {
    TestEmployee employee = CreateEmployee();
    employee.ChangeWage
    (
      UserTestData.OtherHourlyWage,
      UserTestData.WageChangeDate,
      UserTestData.WageChangeDate,
      UserTestData.ActorId,
      UserTestData.NoteId
    );

    Assert.Equal
    (
      UserTestData.OtherHourlyWage,
      employee.GetWageOn(UserTestData.WageChangeDate)?.HourlyWage
    );
  }

  [Fact]
  public void ChangeWage_DayAfterLatestWageStart_IsAccepted()
  {
    TestEmployee employee = CreateEmployee();
    employee.ChangeWage
    (
      UserTestData.OtherHourlyWage,
      UserTestData.Today.AddDays(1),
      UserTestData.Today,
      UserTestData.ActorId,
      UserTestData.NoteId
    );

    Assert.Equal
    (
      new Wage
      (
        UserTestData.HourlyWage,
        UserTestData.Today,
        UserTestData.Today,
        UserTestData.HiredBy,
        null
      ),
      employee.GetWageOn(UserTestData.Today)
    );
    Assert.Equal
    (
      new Wage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.Today.AddDays(1),
        null,
        UserTestData.ActorId,
        UserTestData.NoteId
      ),
      employee.GetWageOn(UserTestData.Today.AddDays(1))
    );
  }

  [Fact]
  public void ChangeWage_WhenScheduled_KeepsOldWageUntilEffectiveFrom()
  {
    TestEmployee employee = CreateEmployee();
    employee.ChangeWage
    (
      UserTestData.OtherHourlyWage,
      UserTestData.WageChangeDate,
      UserTestData.Today,
      UserTestData.ActorId,
      UserTestData.NoteId
    );

    Assert.Equal
    (
      UserTestData.HourlyWage,
      employee.GetWageOn(UserTestData.WageChangeDate.AddDays(-1))?
        .HourlyWage
    );
    Assert.Equal
    (
      UserTestData.OtherHourlyWage,
      employee.GetWageOn(UserTestData.WageChangeDate)?.HourlyWage
    );
  }

  [Fact]
  public void ChangeWage_WithDateBeforeToday_ThrowsAndKeepsWage()
  {
    TestEmployee employee = CreateEmployee(hireDate: UserTestData.Today);

    Assert.Throws<ArgumentException>
    (
      () => employee.ChangeWage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.Today.AddDays(4),
        UserTestData.Today.AddDays(5),
        UserTestData.ActorId,
        UserTestData.NoteId
      )
    );
    AssertOnlyInitialWage(employee);
  }

  [Fact]
  public void ChangeWage_OnLatestWageStart_ThrowsAndKeepsWage()
  {
    TestEmployee employee = CreateEmployee();

    ArgumentException exception = Assert.Throws<ArgumentException>
    (
      () => employee.ChangeWage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.Today,
        UserTestData.Today,
        UserTestData.ActorId,
        UserTestData.NoteId
      )
    );
    Assert.Equal("effectiveFrom", exception.ParamName);
    AssertOnlyInitialWage(employee);
  }

  [Fact]
  public void ChangeWage_BeforeScheduledChange_ThrowsAndKeepsWages()
  {
    TestEmployee employee = CreateEmployee();
    employee.ChangeWage
    (
      UserTestData.OtherHourlyWage,
      UserTestData.WageChangeDate,
      UserTestData.Today,
      UserTestData.ActorId,
      UserTestData.NoteId
    );

    Assert.Throws<ArgumentException>
    (
      () => employee.ChangeWage
      (
        UserTestData.HourlyWage,
        UserTestData.WageChangeDate.AddDays(-1),
        UserTestData.Today,
        UserTestData.ActorId,
        UserTestData.NoteId
      )
    );
    Assert.Equal(2, employee.WageHistory.Count);
    Assert.Equal
    (
      UserTestData.OtherHourlyWage,
      employee.GetWageOn(UserTestData.WageChangeDate)?.HourlyWage
    );
    Assert.Null
    (
      employee.GetWageOn(UserTestData.WageChangeDate)?.EffectiveTo
    );
  }

  [Fact]
  public void ChangeWage_WithEmptyNoteId_ThrowsAndKeepsWages()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.ChangeWage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.WageChangeDate,
        UserTestData.WageChangeDate,
        UserTestData.ActorId,
        Guid.Empty
      )
    );
    AssertOnlyInitialWage(employee);
  }

  [Theory]
  [InlineData(0.0)]
  [InlineData(-1.0)]
  [InlineData(10.555)]
  public void ChangeWage_WithInvalidHourlyWage_ThrowsAndKeepsWage
  (
    double hourlyWage
  )
  {
    TestEmployee employee = CreateEmployee();

    Assert.ThrowsAny<ArgumentException>
    (
      () => employee.ChangeWage
      (
        (decimal)hourlyWage,
        UserTestData.WageChangeDate,
        UserTestData.WageChangeDate,
        UserTestData.ActorId,
        UserTestData.NoteId
      )
    );
    AssertOnlyInitialWage(employee);
  }

  [Fact]
  public void ChangeWage_WithEmptyActorId_ThrowsAndKeepsWage()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<ArgumentException>
    (
      () => employee.ChangeWage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.WageChangeDate,
        UserTestData.WageChangeDate,
        Guid.Empty,
        UserTestData.NoteId
      )
    );
    AssertOnlyInitialWage(employee);
  }

  [Fact]
  public void ChangeWage_BySelf_ThrowsAndKeepsWage()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.ChangeWage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.WageChangeDate,
        UserTestData.WageChangeDate,
        employee.Id,
        UserTestData.NoteId
      )
    );
    AssertOnlyInitialWage(employee);
  }

  [Fact]
  public void ChangeWage_WhenPendingTermination_ThrowsAndKeepsWage()
  {
    TestEmployee employee = CreatePendingTerminationEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.ChangeWage
      (
        UserTestData.HourlyWage,
        UserTestData.WageChangeDate,
        UserTestData.WageChangeDate,
        UserTestData.ActorId,
        UserTestData.NoteId
      )
    );
    AssertOnlyInitialWage(employee);
    AssertPendingTermination(employee, UserTestData.TerminationDate);
  }

  [Fact]
  public void ChangeWage_WhenTerminated_ThrowsAndKeepsWage()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.ChangeWage
      (
        UserTestData.OtherHourlyWage,
        UserTestData.WageChangeDate,
        UserTestData.WageChangeDate,
        UserTestData.ActorId,
        UserTestData.NoteId
      )
    );
    Assert.Single(employee.WageHistory);
    Assert.Equal
    (
      new Wage
      (
        UserTestData.HourlyWage,
        UserTestData.Today,
        UserTestData.Today,
        UserTestData.HiredBy,
        null
      ),
      employee.GetWageOn(UserTestData.Today)
    );
    AssertTerminated(employee);
  }

  [Fact]
  public void CancelScheduledWage_BeforeStart_RemovesItAndRestoresPrevious()
  {
    TestEmployee employee = CreateEmployeeWithScheduledWage();

    employee.CancelScheduledWage(UserTestData.Today, UserTestData.ActorId);

    AssertOnlyInitialWage(employee);
  }

  [Fact]
  public void CancelScheduledWage_DayBeforeStart_IsAccepted()
  {
    TestEmployee employee = CreateEmployeeWithScheduledWage();

    employee.CancelScheduledWage
    (
      UserTestData.WageChangeDate.AddDays(-1),
      UserTestData.ActorId
    );

    AssertOnlyInitialWage(employee);
  }

  [Fact]
  public void CancelScheduledWage_OnStart_ThrowsAndKeepsWages()
  {
    TestEmployee employee = CreateEmployeeWithScheduledWage();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelScheduledWage
      (
        UserTestData.WageChangeDate,
        UserTestData.ActorId
      )
    );
    AssertScheduledWageOpen(employee);
  }

  [Fact]
  public void CancelScheduledWage_WithTwoScheduled_CancelsOnlyLatest()
  {
    TestEmployee employee = CreateEmployeeWithScheduledWage();
    employee.ChangeWage
    (
      UserTestData.HourlyWage,
      UserTestData.WageChangeDate.AddDays(7),
      UserTestData.Today,
      UserTestData.ActorId,
      UserTestData.NoteId
    );

    employee.CancelScheduledWage(UserTestData.Today, UserTestData.ActorId);

    AssertScheduledWageOpen(employee);
  }

  [Fact]
  public void CancelScheduledWage_WithoutScheduledChange_ThrowsAndKeepsWage()
  {
    TestEmployee employee = CreateEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelScheduledWage
      (
        UserTestData.Today,
        UserTestData.ActorId
      )
    );
    AssertOnlyInitialWage(employee);
  }

  [Fact]
  public void CancelScheduledWage_FirstWageOfFutureHire_ThrowsAndKeepsWage()
  {
    DateOnly hireDate = UserTestData.Today.AddDays(5);
    TestEmployee employee = CreateEmployee(hireDate: hireDate);

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelScheduledWage
      (
        UserTestData.Today,
        UserTestData.ActorId
      )
    );
    Assert.Equal
    (
      new Wage
      (
        UserTestData.HourlyWage,
        hireDate,
        null,
        UserTestData.HiredBy,
        null
      ),
      Assert.Single(employee.WageHistory)
    );
  }

  // The rehire starts the day after the termination date, so the old
  // wage ends exactly the day before the rehire wage starts.
  [Fact]
  public void CancelScheduledWage_FirstWageOfFutureRehire_ThrowsAndKeepsWages()
  {
    TestEmployee employee = CreateTerminatedEmployee();
    DateOnly rehireDate = UserTestData.Today.AddDays(1);
    employee.Rehire
    (
      rehireDate,
      UserTestData.ActorId,
      UserTestData.Today,
      UserTestData.OtherHourlyWage
    );

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelScheduledWage
      (
        UserTestData.Today,
        UserTestData.ActorId
      )
    );
    Assert.Equal(2, employee.WageHistory.Count);
    Assert.Equal
    (
      new Wage
      (
        UserTestData.HourlyWage,
        UserTestData.Today,
        UserTestData.Today,
        UserTestData.HiredBy,
        null
      ),
      employee.GetWageOn(UserTestData.Today)
    );
    Assert.Equal
    (
      new Wage
      (
        UserTestData.OtherHourlyWage,
        rehireDate,
        null,
        UserTestData.ActorId,
        null
      ),
      employee.GetWageOn(rehireDate)
    );
  }

  [Fact]
  public void CancelScheduledWage_WhenPendingTermination_ThrowsAndKeepsWages()
  {
    TestEmployee employee = CreateEmployeeWithScheduledWage();
    employee.InitiateTermination
    (
      UserTestData.TerminationDate,
      UserTestData.Today,
      UserTestData.ActorId
    );

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelScheduledWage
      (
        UserTestData.Today,
        UserTestData.ActorId
      )
    );
    AssertPendingTermination(employee, UserTestData.TerminationDate);
    AssertScheduledWageOpen(employee);
  }

  [Fact]
  public void CancelScheduledWage_WhenTerminated_ThrowsAndKeepsWage()
  {
    TestEmployee employee = CreateTerminatedEmployee();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelScheduledWage
      (
        UserTestData.Today,
        UserTestData.ActorId
      )
    );
    AssertTerminated(employee);
    Assert.Equal
    (
      new Wage
      (
        UserTestData.HourlyWage,
        UserTestData.Today,
        UserTestData.Today,
        UserTestData.HiredBy,
        null
      ),
      Assert.Single(employee.WageHistory)
    );
  }

  [Fact]
  public void CancelScheduledWage_WithEmptyActor_ThrowsAndKeepsWages()
  {
    TestEmployee employee = CreateEmployeeWithScheduledWage();

    Assert.Throws<ArgumentException>
    (
      () => employee.CancelScheduledWage(UserTestData.Today, Guid.Empty)
    );
    AssertScheduledWageOpen(employee);
  }

  [Fact]
  public void CancelScheduledWage_BySelf_ThrowsAndKeepsWages()
  {
    TestEmployee employee = CreateEmployeeWithScheduledWage();

    Assert.Throws<InvalidOperationException>
    (
      () => employee.CancelScheduledWage(UserTestData.Today, employee.Id)
    );
    AssertScheduledWageOpen(employee);
  }

  [Fact]
  public void CancelScheduledWage_AfterCancellingTermination_IsAccepted()
  {
    TestEmployee employee = CreateEmployeeWithScheduledWage();
    employee.InitiateTermination
    (
      UserTestData.TerminationDate,
      UserTestData.Today,
      UserTestData.ActorId
    );
    employee.CancelTermination(UserTestData.ActorId);

    employee.CancelScheduledWage(UserTestData.Today, UserTestData.ActorId);

    AssertActiveWithoutTermination(employee);
    AssertOnlyInitialWage(employee);
  }

  private sealed class TestEmployee
  (
    string firstName,
    string lastName,
    string phoneNumber,
    string email,
    DateOnly dateOfBirth,
    DateOnly today,
    Guid hiredBy,
    DateOnly? hireDate,
    decimal hourlyWage,
    EmergencyContact emergencyContact
  ) : Employee
  (
    firstName,
    lastName,
    phoneNumber,
    email,
    dateOfBirth,
    today,
    hiredBy,
    hireDate,
    hourlyWage,
    emergencyContact
  )
  {
    public void CallFinalizeTerminationCore(DateOnly today, Guid actorId)
      => FinalizeTerminationCore(today, actorId);
  }
}
