# Phase 3: manual test cases and their automated tests

Every black box test case of the Phase 3 report has an automated test with the same ID in
`tests/e2e/specs/phase3.spec.ts` (Playwright, desktop Chrome). The manual cases stay in the report,
and the unit tests in `tests/PetCare.Tests` are not changed.

| | Count |
|---|---|
| Phase 3 test cases run in the browser | 20 |
| Run by hand | 18 (TC01 to TC12, R1 to R5, AP01) |
| Run with a script in the browser | 2 (AP02, AP03) |
| Automated | 20 |
| Still manual | 0 |

The other 24 test cases of Phase 3 (basis paths P01 to P24) were automated from the start, in
`tests/PetCare.Tests/SignatureTests.cs`.

## Map

### R-1: date of birth (equivalence partitions and boundary values)

The steps are the same in every case: sign in as a pet owner, open Add a pet, fill the form, press Add pet, and read the result.

| ID | Date typed by hand | Date in the automated test | Expected result | Automated test |
|---|---|---|---|---|
| TC01 | 17/12/2026 | tomorrow | Rejected: "Please enter a value less than or equal to (today)" | `TC01 a date of birth of tomorrow is rejected` |
| TC02 | 16/12/2026 | today | Under 1 month old | `TC02 the age is "Under 1 month"` |
| TC03 | 17/11/2026 | 1 month ago, plus 1 day | Under 1 month old | `TC03 the age is "Under 1 month"` |
| TC04 | 16/11/2026 | 1 month ago | 1 month old | `TC04 the age is "1 month"` |
| TC05 | 17/10/2026 | 2 months ago, plus 1 day | 1 month old | `TC05 the age is "1 month"` |
| TC06 | 16/10/2026 | 2 months ago | 2 months old | `TC06 the age is "2 months"` |
| TC07 | 16/06/2026 | 6 months ago | 6 months old | `TC07 the age is "6 months"` |
| TC08 | 17/12/2024 | 24 months ago, plus 1 day | 23 months old | `TC08 the age is "23 months"` |
| TC09 | 16/12/2024 | 24 months ago | 2 years old | `TC09 the age is "2 years"` |
| TC10 | 16/12/2021 | 5 years ago | 5 years old | `TC10 the age is "5 years"` |
| TC11 | 17/12/1986 | 40 years ago | 40 years old | `TC11 the age is "40 years"` |
| TC12 | 16/12/1986 | 40 years and 1 day ago | Rejected: "The date of birth cannot be more than 40 years ago." | `TC12 a date of birth of 40 years and one day ago is rejected` |

### R-2: login (decision table)

| ID | Test input | Expected result | Automated test |
|---|---|---|---|
| R1 | An email that is not registered | Incorrect email or password. | `R1 an email that is not registered is refused` |
| R2 | An account suspended by the admin, correct password | This account is suspended. Reason: ... | `R2 a suspended account is refused with the correct password` |
| R3 | 5 wrong passwords, then the correct one | Too many failed attempts. Try again in 10 minutes. | `R3 after 5 wrong passwords the correct password is refused` |
| R4 | A registered email, one wrong password | Incorrect email or password. | `R4 a registered email with a wrong password is refused` |
| R5 | A registered email, correct password | The pet owner dashboard opens | `R5 a registered email with the correct password opens the dashboard` |

### R-4: completing an appointment (decision table)

| ID | Condition | Expected result | Automated test |
|---|---|---|---|
| AP01 | Approved, the start time has not come | Rejected: "This appointment has not started yet." The status stays Approved. | `AP01 an approved appointment cannot be completed before its start time` |
| AP02 | Not approved | Rejected: "Only approved appointments can be completed." The status stays Requested. | `AP02 an appointment that is not approved cannot be completed` |
| AP03 | Approved, the start time has passed | "Consultation marked as completed." The status is Completed. | `AP03 an approved appointment is completed after its start time` |

## What is different from the manual run

- **Dates.** The age depends on today, so fixed dates would give other ages on another day. Each test keeps the same distance from today as the manual date had on the day of the manual run.
- **TC12.** The date field now has a minimum, so the browser refuses the date first. The test checks that message, then removes the minimum and checks the message of the site itself, which is the one in the manual case.
- **R2 and R3.** Each test makes its own new account, so a suspended or locked account never stops another test.
- **AP01.** In the manual run on version 1 this case failed (BUG-004). The bug is fixed, so the automated test passes and protects the fix.
- **AP02.** The page has no button for this case, so the test sends the request directly to the server.
- **AP03.** Nobody can book in the past, so the test moves the start time of its own appointment in the test database with `sqlcmd`. It refuses any database whose name does not contain `UITest`.

## How to run

1. Run PetCare on `http://localhost:5199` with a separate test database named `PetCare_UITest`.
2. Copy `tests/e2e/test-accounts.example.json` to `tests/e2e/test-accounts.json` and fill it in.
3. In `tests/e2e`:

```powershell
npm.cmd install
npx.cmd playwright install chromium
npx.cmd playwright test --project=phase3
```

Other commands:

```powershell
npx.cmd playwright test --project=phase3 -g TC12
npx.cmd playwright test --project=desktop --project=mobile
npx.cmd playwright test
```

Optional settings: `PETCARE_URL` (the address of the site), `PETCARE_TEST_SQLSERVER` (default `.`) and `PETCARE_TEST_DB` (default `PetCare_UITest`).
