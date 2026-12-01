# TheLearningParadise

A professional ASP.NET Core MVC learning platform using **SQL Server + Entity Framework Core migrations**. The database can be inspected and managed with Microsoft SQL Server Management Studio (SSMS).

## Requirements

- Visual Studio 2022 or newer
- .NET 8 SDK
- SQL Server 2019+ (Express, Developer, or another local SQL Server instance)
- SQL Server Management Studio (SSMS)
- Visual Studio's **Package Manager Console** for EF Core migration commands

## Your SQL Server connection

This package is configured for the SQL Server instance shown in your SSMS screenshot:

```text
.\SQLEXPRESS
```

The connection string in `appsettings.json` is:

```text
Server=.\SQLEXPRESS;Database=TheLearningParadise;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True
```

If your Windows computer name changes, update only the `Server=` part to the server name shown by SSMS.

## First-time database setup

This version uses **EF Core migrations**, not `EnsureCreated()`.

1. Open `TheLearningParadise.sln` in Visual Studio.
2. Make sure SQL Server Express is running.
3. Open **Tools → NuGet Package Manager → Package Manager Console**.
4. Make sure the **Default project** is `TheLearningParadise`.
5. Run:

```powershell
Update-Database
```

The project already contains the initial migration, so you do **not** need to run `Add-Migration InitialCreate` for the supplied version.

After it succeeds, refresh **Databases** in SSMS. You should see:

```text
TheLearningParadise
```

Then expand `Tables` to see the application tables.

## If you already have an older TheLearningParadise database

If the database was previously created by an older `EnsureCreated()` version, it will not contain the EF migrations history table. For a clean development reset, back up anything you need and drop the old `TheLearningParadise` database in SSMS, then run:

```powershell
Update-Database
```

This creates the schema from the committed migration and records it in `__EFMigrationsHistory`.

Do not drop an existing database if it contains data you need to keep. In that case, stop and create a dedicated schema migration/baseline for that existing database instead of applying the initial migration over it.

## Running the application

After `Update-Database` succeeds:

1. Build the solution with **Build → Build Solution**.
2. Press **F5** or click the green **TheLearningParadise** run button.
3. The browser opens at the HTTPS development URL.
4. The application runs the committed migrations at startup and then executes the SQL Server seed routine.

The startup code uses `Database.MigrateAsync()` and **does not use `EnsureCreated()`**.

## Demo accounts

- Admin: `admin` / `Admin@123`
- Student: `student` / `Student@123`
- Instructor: `instructor` / `Teacher@123`

Change these passwords before using the application outside development.

## Seed data

The application seeds the SQL Server database after migrations are applied. The seed routine creates demo accounts, learning resources, courses, assessment content and virtual labs when the corresponding tables are empty.

The seed routine is idempotent for the main collections, so starting the application again does not continually duplicate the demo catalogue.

## EF Core migration workflow for future schema changes

When you change a model later, use the Package Manager Console:

```powershell
Add-Migration DescribeYourChange
Update-Database
```

For example:

```powershell
Add-Migration AddThumbnailUrl
Update-Database
```

Commit both the migration and the model snapshot with the project.

## Project features

- Student registration and login
- Role-based administrator access
- Course/resource catalogue
- Course progress tracking
- Assessments
- Virtual programming labs
- Lab attempts and completion tracking
- Resource contribution and approval workflow
- Forum
- Payment records
- Help/about pages
- SQL Server persistence managed through SSMS
- EF Core migrations for versioned database schema


## Important migration repair included

This package uses migration `202610030002_CompleteSqlServerSchema`. It intentionally supersedes the earlier `202610030001_InitialCreate` migration. This is important if a previous project run left only `__EFMigrationsHistory` in `TheLearningParadise`: EF Core will see the new migration as pending and create the actual application tables.

You do not need to delete the database or run `Add-Migration` again. In Visual Studio Package Manager Console, with `TheLearningParadise` selected as the Default project, run:

```powershell
Update-Database
```

Then refresh `TheLearningParadise` in SSMS and confirm the application tables are present.

## Database repair behavior

This build uses SQL Server and EF Core migrations. On startup it checks for a specific broken development state where the database exists but contains no application tables (only `__EFMigrationsHistory`). In that state it automatically removes the empty/stale database and reruns the committed migrations before seeding data. It does not reset a database that already contains application tables.

The normal Package Manager Console command remains:

```powershell
Update-Database
```

## SQL Server recovery behavior
The application uses EF Core migrations and does not use EnsureCreated. On startup it applies migrations, then verifies that the required `dbo.Users` table exists. If a previous broken development database contains migration history but no application schema, the database is reset and the committed migration is applied again before seed data runs.


## Learning experience v5
- My Learning now shows verified paid-course count, pending payments, progress, labs and notifications.
- Admin payment verification creates an in-app student notification and unlocks the course.
- Courses have substantial seeded modules, practical tasks, real embedded YouTube lessons and local downloadable PDF notes.
- Progress is activity based: reading completion + video completion + PDF completion. Courses reach 100% only after all required activities are completed.
- Completed courses generate a downloadable PDF certificate that can also be opened and printed from the browser.
- The same TheLearningParadise logo is used in the navigation and footer across Home, Explore, Practice, Virtual Labs, Community, About and learning pages.
- My Learning is available to authenticated students, instructors and administrators so the admin dashboard link no longer dead-ends on AccessDenied.

Demo accounts:
- Admin: `admin` / `Admin@123`
- Student: `student` / `Student@123`
- Instructor: `instructor` / `Teacher@123`

Development database note: this project uses a development recovery guard. If the SQL Server database is missing either `dbo.Users` or `dbo.Notifications`, startup resets the development database and recreates the current EF model with `EnsureCreatedAsync()`. Do not use that reset behavior against production data.

## v6 learning workflow

The development version uses the current EF Core model as the SQL Server schema source. On startup it checks for the current application tables and the module/progress columns; if an older development database is missing the current schema, it is recreated with `EnsureCreatedAsync` before seed data runs. This avoids mixing `EnsureCreated` and `MigrateAsync` and prevents stale migration history from making SQL Server report that a table is already applied when it is missing.

For this packaged development version, **do not run `Add-Migration` or `Update-Database` before starting the application**. Open the solution and run it with Visual Studio. The app creates the current schema automatically.

### Course learning flow

Each course is split into five sequential modules. A learner reads Module 1, confirms the module checkpoint, then uses Next Module to continue. The server prevents skipping ahead. Course progress is calculated from the five module checkpoints plus the required video and PDF activities. A self-assessment is feedback only and cannot shortcut the learning path to 100%.

When all required activities are complete, the course reaches 100% and a completion certificate becomes available as a printable/downloadable PDF.

### Included study material

The `wwwroot/pdfs` folder contains original course notes generated for the sample courses. They are downloadable from the course learning page and are also embedded in the PDF viewer. YouTube embeds are used for the video lessons so learners can watch real educational videos without the project storing copyrighted video files locally.


Learning interaction update: module completion no longer uses scroll detection, IntersectionObserver, countdowns, or artificial waiting. The Complete Module button is immediately available after the learner finishes reading, and the request shows a short saving state with retry behavior if the network request fails. PDF completion is also immediately responsive rather than waiting for a viewer timer.

## v13 fixes

- **Complete Module button** now saves and opens the next module. The script posted its own function source instead of the word `module` (a JavaScript shorthand-property bug), so the server rejected every request. This also affected the PDF and video completion buttons, which is why courses could not reach 100% or unlock the certificate.
- **Virtual lab live preview**: web labs update as you type (toggle with *Auto-update*), the editor and result sit side by side on wide screens, *Run tests* works again (it was reading a sandboxed iframe that is intentionally unreadable), and Admin/Instructor accounts can open labs instead of getting *Access denied*.
- `site.css` / `site.js` now use `asp-append-version`, so browsers can no longer keep serving a stale copy after an update.

## v14 fixes

- **Virtual lab buttons / preview**: the lab script now lives in `wwwroot/js/lab.js` (no Razor inside it). Run, Tests and Reset are never disabled while a Python/SQL engine downloads, engine downloads time out instead of hanging, and a failed download is retried on the next Run (it used to be cached as failed until reload).
- **Reset** now restores the lab's original starter code. Before, after *Save progress* it restored the saved code, so it looked like it did nothing.
- Python labs: multi-line `print` output no longer runs together on one line, each run starts with a clean namespace, and a real Python error is shown as an error instead of being replaced by a "beginner fallback" result.
- **Certificate**: new template (`wwwroot/certificates/certificate-template.jpg`, source PDF alongside). The old image had a placeholder name baked in, which showed through behind student names. Names and course titles are now measured and fitted (long names wrap onto two lines), accents are converted (José -> Jose), numbers/dates no longer depend on the server's regional settings, and the template path no longer depends on the working directory.

## v15 changes

- **Complete Module** is now a normal form post + server redirect (`StudentController.CompleteModule`), so it works even if page JavaScript fails; errors are shown as a message.
- **Home page / layout**: "Create account" links, the sign-up banner and footer links are hidden when signed in; the Register/Login pages send signed-in users to their profile.
- **Discussions**: replies (with replies-to-replies), like/dislike on posts and replies, delete own posts/replies (staff can delete any), and notifications for replies. Shared links appear as a thumbnail card first (YouTube thumbnail + real title via YouTube oEmbed; other sites via their Open Graph image), then the title and an "Open resource" link. Link lookups only reach public internet addresses (SSRF-safe).
- **Profiles**: every user has a profile dashboard (`/Profile`) with picture upload, bio, stats, certificates, quiz/lab history, their discussions, and a change-password form. The avatar appears in the navigation and in discussions.
- **Payments**: Admin > Payments > "Bank QR & payment settings" lets the admin upload their own bank QR and account details. After a student presses **Pay now**, that QR is shown with the exact amount, a copyable order ID and the account details. Your Fonepay QR ships as the default (`wwwroot/uploads/qr/fonepay-qr.jpeg`). Payment screenshots are now verified to be real images.
- **My courses**: the dashboard separates **purchased** courses (with purchase date) from free ones; Explore marks owned courses as PURCHASED.
- **Self-assessments**: 160 questions covering all 28 courses (10-20 each), search/filter, best-score badges, and a full answer review with explanations on the result page.
- **Database**: new tables/columns are added automatically at startup by `Data/DatabaseUpgrade.cs` (existing data is kept; nothing is dropped).
