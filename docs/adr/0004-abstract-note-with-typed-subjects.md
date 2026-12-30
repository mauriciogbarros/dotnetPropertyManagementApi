# ADR 0004: An abstract note with typed subjects

**Status:** Accepted
**Date:** 2026-12-30
**Related:** [ADR 0003](0003-owned-value-object-histories.md), [Design.md, entities](../Design.md#31-people-and-access), [Design.md, decision log](../Design.md#8-decision-log)

## Context

A wage change refers to an employee note that explains it (ADR 0003, 2026-12-10 update), and managers keep a journal about each employee. Design.md planned this as `EmployeeNote` alone, and deferred a generic note "until a second use appears", with its own ADR.

Before building it, Mauricio raised that notes will be needed by other entities too, and that the note type should therefore live at a lower level of the domain, usable by any entity. His first shape was one generic `Note` with `Id`, `WrittenById`, `WrittenToId`, `WrittenAt` and `Text`.

The forces at play:

- **Shared rules should be written once.** Every note has an author, a moment and a text, with the same checks: the author is required, the moment is in UTC, the text is required, trimmed and limited in length.
- **The database should guarantee links.** A foreign key points to one table. A `written_to_id` that may be an employee, a unit or a ticket cannot have one, so a note could point to a row that does not exist.
- **The subject's type matters.** Listing the notes about a unit, or deciding who may read a note, needs to know what the note is about. A generic id would need a `TargetType` column and a filter on it everywhere.
- **Rules differ by subject.** "The author is never the subject" only applies to employees. Who may read a note differs as well: an employee reads the notes about themselves.

### Alternatives considered

- **`EmployeeNote` alone, as planned.** The smallest step, but the shared rules would be copied into each later kind of note. Rejected now that more uses are expected.
- **One generic `Note` with `WrittenToId` and a `TargetType`.** One table and one class, and notes can be listed across subjects. But there is no foreign key, every query filters on the type, and the per-subject rules become branches on `TargetType`. Rejected: nothing in the plan needs notes listed across subjects.

## Decision

1. **`Note` is an abstract class in the Domain layer** (`Domain/Notes/Note.cs`, namespace `PropertyManagement.Backend.Domain.Notes`), inheriting `Entity`. It holds `WrittenById`, `WrittenAt` and `Text`, all get-only: a note is never edited or deleted, and a mistake is corrected with a new note.
2. **`Note`'s protected constructor** is `Note(string text, DateTimeOffset now, Guid writtenById)` and checks the shared rules:
   - `writtenById` is not empty (`Guard.ThrowIfEmpty`);
   - `now` is in UTC: `now.Offset != TimeSpan.Zero` throws `ArgumentException`. Npgsql refuses to write a non-UTC `DateTimeOffset` to `timestamptz`, so the mistake is caught where it is made instead of at save time;
   - the text is required (`ArgumentException.ThrowIfNullOrWhiteSpace`) and trimmed, and the trimmed text is at most **2000** characters (`public const int MaxTextLength = 2000`), checked in the domain so the value saved is exactly the value checked. The database column gets the same limit.
3. **Each kind of note is a sealed subclass with a typed subject.** The first is `EmployeeNote` (`Domain/Users/Employees/EmployeeNote.cs`): `EmployeeNote(Guid employeeId, string text, DateTimeOffset now, Guid writtenById)`. It adds `EmployeeId` (guarded) and refuses `writtenById == employeeId` with an `ArgumentException` (`ParamName` `writtenById`): in a constructor there is no state yet, so the problem is two arguments that do not fit together. A later kind (for example `UnitNote` with `UnitId`) adds its own subject and rules.
4. **Each kind maps to its own table** with a real foreign key to its subject (`employee_note.employee_id`). `Note` is not an EF Core entity type of its own; its properties are mapped as part of each subclass. `Wage.NoteId` keeps its foreign key to `employee_note`.
5. **Who may write a note is a role rule**, enforced in the Application layer (managers; the admin only together with a manager's wage change). The domain enforces only what it can know: the author is given, and is not the employee the note is about.

## Consequences

### Easier

- The text, time and author rules are written and tested once, in `Note`.
- Every note keeps a foreign key to its subject, so the database refuses notes about rows that do not exist.
- Adding a kind of note is one small class and one table, without touching existing notes.

### Harder

- Constructor order: C# runs `Note`'s checks before `EmployeeNote`'s. A failure in the subclass throws after the base has assigned its own properties, but the object is never returned, so no half-built note escapes.
- Two classes to read instead of one for each kind of note.

### Known limits

- Notes cannot be listed across subjects ("all notes this week, about anything") without a query per table. If that need appears, revisit this decision, for example with table-per-hierarchy mapping and a discriminator.

### To keep doing

- Put rules shared by every note in `Note`, and rules about a subject in its subclass.
- Give each kind of note a typed subject id with a foreign key; never a generic id.
