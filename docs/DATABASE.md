# Database design

SQL Server, EF Core Code First. Enums are stored as readable strings. All timestamps are UTC.

| Table | Purpose | Key columns / relations |
|---|---|---|
| AspNetUsers (`ApplicationUser`) | Identity user + profile | FullName, IsVerified, IsSuspended, SuspensionReason, CreatedAtUtc |
| AspNetRoles / UserRoles | `PetOwner`, `Veterinarian`, `Admin` | Identity |
| VeterinarianProfiles | Vet application and profile | UserId (1:1, unique), Specialization, CvPath/CertificatePath/IdCardPath, ApprovalStatus, RejectionReason, IsVerified, ReviewedBy |
| VetAvailabilities | Weekly working hours | VeterinarianProfileId (cascade), DayOfWeek, StartTime, EndTime |
| Pets | Pet profile | OwnerId (restrict), Species, Gender, Breed, DateOfBirth, PhotoPath, IsDeleted; index (OwnerId, IsDeleted) |
| MedicalRecords | History entries | PetId (cascade), Type, Title, Diagnosis, Treatment, Medication, RecordDate, NextDueDate, CreatedByUserId (restrict); index (PetId, RecordDate) |
| MedicalAttachments | Uploaded reports/photos | MedicalRecordId (cascade), StoredPath, OriginalName, ContentType |
| CareReminders | Care tasks | PetId (cascade), Category, DueAtUtc, NotifyBeforeMinutes, NotifyAtUtc, Recurrence, Status, NotificationSent; index (Status, NotifyAtUtc) |
| Notifications | In-app notifications | RecipientUserId (cascade), Type, IsRead, LinkUrl, **DedupeKey (unique, filtered)**; index (Recipient, IsRead, CreatedAtUtc) |
| Appointments | Consultations | PetId, OwnerId, VeterinarianProfileId (all restrict), ScheduledStartUtc, DurationMinutes, Status, ProposedStartUtc; index (Vet, Start) |
| ConsultationMessages | Chat | AppointmentId (cascade), SenderId (restrict), Content, IsRead |
| CareArticles | Tips and guides | Slug (unique), Category, TargetSpecies?, IsPublished |
| Complaints | User reports | SubmittedById, AgainstUserId?, Status, AdminResponse, ActionTaken |
| SupportTickets / SupportTicketReplies | Support | UserId; Reply: TicketId (cascade), IsStaff |
| Announcements | Admin notices | Audience, StartsAtUtc, ExpiresAtUtc |
| SystemSettings | Key/value settings | Key (unique) |
| AuditLogs | Activity log | UserId?, Action, EntityType, EntityId, TimestampUtc (indexed) |

Cascade paths are kept single per table to satisfy SQL Server's rules; user-owned data uses `Restrict` because accounts are suspended, not deleted.
