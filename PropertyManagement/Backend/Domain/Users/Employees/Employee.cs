namespace PropertyManagement.Backend.Domain.Users.Employees;

public abstract class Employee : User
{
  private readonly List<Wage> _wageHistory = [];

  public Guid HiredBy { get; private set; }
  public Guid? TerminatedBy { get; private set; }
  public DateOnly HireDate { get; private set; }
  public DateOnly? TerminationDate { get; private set; }
  public EmploymentStatus Status { get; private set; }
  public EmergencyContact EmergencyContact { get; private set; } = null!;
  public IReadOnlyList<Wage> WageHistory => _wageHistory.AsReadOnly();

  // Used by EF Core when loading from the database.
  protected Employee() { }

  protected Employee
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
  ) : base(firstName, lastName, phoneNumber, email, dateOfBirth, today)
  {
    Guard.ThrowIfEmpty(hiredBy);
    ArgumentNullException.ThrowIfNull(emergencyContact);
    HireDate = GetHireDate(hireDate, today);
    Wage wage = new(hourlyWage, HireDate, null, hiredBy, null);
    _wageHistory.Add(wage);
    EmergencyContact = emergencyContact;
    Status = EmploymentStatus.Active;
    HiredBy = hiredBy;
  }

  public void UpdateEmergencyContact(EmergencyContact emergencyContact)
  {
    ArgumentNullException.ThrowIfNull(emergencyContact);
    CheckIsActive();
    EmergencyContact = emergencyContact;
  }

  public void InitiateTermination
  (
    DateOnly terminationDate,
    DateOnly today,
    Guid initiatedBy
  )
  {
    CheckTerminationDate(terminationDate, today);
    CheckActorId(initiatedBy);
    CheckEmploymentStatus(EmploymentStatus.Active);
    int indexOpenWage = GetOpenWageIndex();
    if (indexOpenWage == -1) throw new InvalidOperationException
    (
      "Termination cannot be initiated: the employee has no open wage."
    );
    if (_wageHistory[indexOpenWage].EffectiveFrom > terminationDate)
      throw new InvalidOperationException
      (
        "Cancel the scheduled wage change before initiating this termination."
      );
    Status = EmploymentStatus.PendingTermination;
    TerminationDate = terminationDate;
    TerminatedBy = initiatedBy;
  }

  public void CancelTermination(Guid cancelledBy)
  {
    CheckActorId(cancelledBy);
    CheckEmploymentStatus(EmploymentStatus.PendingTermination);
    Status = EmploymentStatus.Active;
    TerminationDate = null;
    TerminatedBy = null;
  }

  public void Rehire
  (
    DateOnly hireDate,
    Guid hiredBy,
    DateOnly today,
    decimal hourlyWage
  )
  {
    Guard.ThrowIfEmpty(hiredBy);
    CheckEmploymentStatus(EmploymentStatus.Terminated);
    DateOnly rehireDate = GetHireDate(hireDate, today);
    CheckRehireDate(rehireDate);
    Wage wage = new(hourlyWage, rehireDate, null, hiredBy, null);
    _wageHistory.Add(wage);
    HireDate = rehireDate;
    HiredBy = hiredBy;
    Status = EmploymentStatus.Active;
    Activate();
    TerminationDate = null;
    TerminatedBy = null;
  }

  public Wage? GetWageOn(DateOnly date)
  {
    return _wageHistory.FirstOrDefault
    (
      wage => wage.EffectiveFrom <= date &&
        (wage.EffectiveTo is null || date <= wage.EffectiveTo)
    );
  }

  public void ChangeWage
  (
    decimal hourlyWage,
    DateOnly effectiveFrom,
    DateOnly today,
    Guid changedBy,
    Guid noteId
  )
  {
    CheckActorId(changedBy);
    CheckEmploymentStatus(EmploymentStatus.Active);
    if (effectiveFrom < today) throw new ArgumentException
    (
      "A wage change cannot start before today.",
      nameof(effectiveFrom)
    );
    int indexOpenWage = GetOpenWageIndex();
    if (indexOpenWage == -1) throw new InvalidOperationException
    (
      "Wage cannot be changed: the employee has no open wage."
    );
    if (effectiveFrom <= _wageHistory[indexOpenWage].EffectiveFrom)
      throw new ArgumentException
      (
        "A wage change must start after the latest wage starts.",
        nameof(effectiveFrom)
      );
    Wage newWage = new
    (
      hourlyWage, effectiveFrom, null, changedBy, noteId
    );
    _wageHistory[indexOpenWage] = _wageHistory[indexOpenWage]
      .ClosedOn(effectiveFrom.AddDays(-1));
    _wageHistory.Add(newWage);
  }

  public void CancelScheduledWage(DateOnly today, Guid cancelledBy)
  {
    CheckActorId(cancelledBy);
    CheckEmploymentStatus(EmploymentStatus.Active);
    int indexOpenWage = GetOpenWageIndex();
    if (indexOpenWage == -1) throw new InvalidOperationException
    (
      "Wage cannot be cancelled: the employee has no open wage."
    );
    Wage openWage = _wageHistory[indexOpenWage];
    if (openWage.EffectiveFrom <= today)
      throw new InvalidOperationException
      (
        "A wage that has already started cannot be cancelled."
      );
    if (openWage.EffectiveFrom == HireDate)
      throw new InvalidOperationException
      (
        "Cannot cancel the first wage of a hire or rehire."
      );
    Wage previousWage = _wageHistory[indexOpenWage - 1];
    Wage restoredWage = new
    (
      previousWage.HourlyWage,
      previousWage.EffectiveFrom,
      null,
      previousWage.SetBy,
      previousWage.NoteId
    );
    _wageHistory.RemoveAt(indexOpenWage);
    _wageHistory[indexOpenWage - 1] = restoredWage;
  }

  protected void FinalizeTerminationCore(DateOnly today, Guid finalizedBy)
  {
    CheckActorId(finalizedBy);
    CheckEmploymentStatus(EmploymentStatus.PendingTermination);
    if (today < HireDate) throw new InvalidOperationException
    (
      "Termination cannot be finalised before the hire date."
    );
    int indexOpenWage = GetOpenWageIndex();
    if (indexOpenWage == -1) throw new InvalidOperationException
    (
      "No open wage found, unable to finalize termination."
    );
    DateOnly finalDate = TerminationDate!.Value < today
      ? TerminationDate!.Value
      : today;
    if (_wageHistory[indexOpenWage].EffectiveFrom > finalDate)
      throw new InvalidOperationException
      (
        "A wage change starts after this date: cancel the termination, then the wage change."
      );
    TerminationDate = finalDate;
    Wage openWage = _wageHistory[indexOpenWage];
    _wageHistory[indexOpenWage] = openWage
      .ClosedOn(finalDate);
    Status = EmploymentStatus.Terminated;
    Deactivate();
  }

  private static DateOnly GetHireDate(DateOnly? hireDate, DateOnly today)
  {
    if (hireDate < today) throw new ArgumentException
    (
      "Hire date must be today or later.",
      nameof(hireDate)
    );
    return hireDate ?? today;
  }

  private void CheckEmploymentStatus(EmploymentStatus requiredStatus)
  {
    if (Status != requiredStatus)
    {
      throw new InvalidOperationException
      (
        $"Invalid operation: Status must be {requiredStatus}."
      );
    }
  }

  private void CheckRehireDate(DateOnly rehireDate)
  {
    if (TerminationDate is not null && rehireDate <= TerminationDate)
      throw new ArgumentException
      (
        "Rehire date must be after the termination date.",
        nameof(rehireDate)
      );
  }

  private void CheckTerminationDate
  (
    DateOnly terminationDate, DateOnly today
  )
  {
    if (terminationDate < today) throw new ArgumentException
    (
      "Termination date cannot be before today.",
      nameof(terminationDate)
    );
    if (terminationDate < HireDate) throw new ArgumentException
    (
      "Termination date cannot be before hire date.",
      nameof(terminationDate)
    );
  }

  private void CheckActorId(Guid actorId)
  {
    Guard.ThrowIfEmpty(actorId);
    if (actorId == Id)
    {
      throw new InvalidOperationException
      (
        "An employee cannot change their own employment status or wage."
      );
    }
  }

  private int GetOpenWageIndex() => _wageHistory.FindIndex
  (
    wage => wage.EffectiveTo is null
  );
}
