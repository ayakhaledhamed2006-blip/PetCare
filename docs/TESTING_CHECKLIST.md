# Manual testing checklist

Use three browser profiles (owner, vet, admin) so sessions do not mix. Tick each item.

## Setup
- [ ] App starts, database is created, admin can sign in (`/Account/Login`).
- [ ] Settings page lists six settings and saves valid values; invalid values (e.g. upload size 0) show an error.

## Authentication
- [ ] Owner registration works, weak password is rejected, duplicate email shows an error, user lands on the owner dashboard.
- [ ] Vet registration requires all three documents; a `.txt` renamed to `.pdf` is rejected; a valid application lands on "under review".
- [ ] Pending vet cannot open `/Vet/Dashboard` (access denied) and sees the status page.
- [ ] Login errors say "Incorrect email or password"; 5 wrong attempts lock the account for 10 minutes.
- [ ] Forgot password (dev): confirmation page shows the link; the link resets the password once.
- [ ] Logout works from the sidebar and the user menu.
- [ ] An owner cannot open `/Admin/...` or `/Vet/...` (access denied).

## Admin: vets
- [ ] Application appears with a notification to the admin; documents open in a new tab.
- [ ] Reject without a reason is blocked; with a reason the vet sees it and can resubmit.
- [ ] Approve: the vet gets a notification and can open the vet dashboard. "Mark as verified" works only after approval.
- [ ] Suspending a user signs them out on the next click; they cannot sign in and the reason is shown; reinstate restores access.

## Pets
- [ ] Add pet (with and without photo), invalid photo type rejected, future birth date rejected.
- [ ] Search, species filter and sorting work; empty state shows when nothing matches.
- [ ] Edit pet and remove photo. Delete asks for confirmation; deleted pet disappears, reminders cancelled, upcoming appointments cancelled with a vet notification.
- [ ] Owner B cannot open owner A's pet by changing the id in the URL (404), nor its photo or attachments.

## Medical records
- [ ] Add records of each type with a PDF and an image; they appear in the timeline and the owner gets a notification.
- [ ] "Create a reminder" with a next due date creates a reminder at 09:00 that day.
- [ ] Edit, remove an attachment, delete a record (confirmation).
- [ ] More than 5 attachments or a file over the size limit is rejected.

## Reminders and notifications
- [ ] Create a reminder 2 minutes ahead with "At the time"; within about a minute the bell badge increments and a toast appears (SignalR).
- [ ] Restart the app: no duplicate notification for the same reminder.
- [ ] Mark done: one-off becomes Completed; weekly rolls to next week. Edit changes the date and re-arms the notification. Cancel stops notifications.
- [ ] Bell dropdown: open an item (marks read and navigates), "Mark all as read", the full list at `/Notifications` with Unread filter and paging.
- [ ] A user never sees another user's notifications.

## Appointments and chat
- [ ] Vet adds weekly hours; booking outside them is rejected; overlapping an existing request is rejected; less than 2 hours ahead is rejected.
- [ ] Owner books; vet gets a notification, approves; owner gets a notification and chat opens.
- [ ] Vet proposes a new time; owner accepts (becomes approved) or declines (cancelled). Both sides get notifications.
- [ ] Vet can now see the pet under Patients, add a record (owner notified) and edit only their own records.
- [ ] Vet without an appointment for a pet gets 404 for that pet.
- [ ] Chat between owner and vet updates live in both browsers; a third user gets "not available".
- [ ] Complete a consultation; follow-up chat still works. Cancel by either side notifies the other.

## Content, support, announcements
- [ ] Pet guide shows dog/cat tips; article search and filters work; the quiz requires all answers and shows explained scores.
- [ ] Admin creates, unpublishes, edits and deletes an article; script tags in content are shown as text.
- [ ] Owner opens a ticket; admin replies; owner is notified and can answer; closing a ticket blocks replies.
- [ ] Complaint with and without a related vet; admin sets status, action and response; user is notified.
- [ ] Announcement to "Pet owners" shows a banner and a notification for owners only. Maintenance notice setting shows a banner for everyone.

## UI
- [ ] Landing page, auth pages and dashboards at desktop, tablet and phone widths (sidebar becomes a drawer).
- [ ] Keyboard: skip link, focus outlines, modal confirmation dialogs usable with Tab/Enter/Esc.
- [ ] No broken images or dead links; every button performs an action.
