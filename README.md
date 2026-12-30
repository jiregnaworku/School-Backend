# YAM School Management Backend (.NET 8 + XAMPP MySQL)

ASP.NET Core 8 Web API connected to **XAMPP MySQL / MariaDB** (`yam_school_db`), keeping full API compatibility with `School-frontend` (`http://localhost:5050`).

## Database Configuration

Set `DatabaseProvider` in `appsettings.json`:

- **`MySql` (default — XAMPP):** Uses `ConnectionStrings:MySqlConnection`:
  ```json
  "DatabaseProvider": "MySql",
  "ConnectionStrings": {
    "MySqlConnection": "Server=127.0.0.1;Port=3306;Database=yam_school_db;User=root;Password=;"
  }
  ```
- **`Sqlite`:** Zero-setup local SQL file (`school.db`).
- **`SqlServer`:** Local SQL Server / LocalDB / Express (`ConnectionStrings:SqlServerConnection`).

Tables are automatically created and default users are seeded on startup (`DbSeeder.SeedAsync`).

## Seeded Accounts

| Role | Staff ID | Email | Password |
|---|---|---|---|
| Admin | `A001` | `admin@yamschool.local` | `adminpass` |
| Director | `D100` | `director@yamschool.local` | `directorpass` |
| Registrar | `R100` | `registrar@yamschool.local` | `registrarpass` |
| Teacher | `T100` | `teacher@yamschool.local` | `teachpass` |
| Accountant | `S200` | `accountant@yamschool.local` | `staffpass` |
| Student | `ST100` | `student@yamschool.local` | `studentpass` |

## Running

Make sure **MySQL is started in XAMPP**, then run:

```cmd
dotnet restore
dotnet run
```

*(If `dotnet` is not recognized in an already-open Command Prompt, reopen it or run `set PATH=%PATH%;%USERPROFILE%\.dotnet`.)*

- API base URL: `http://localhost:5050` *(port `5000` is reserved on this Windows machine)*
- Swagger UI: `http://localhost:5050/swagger`
- phpMyAdmin: `http://localhost/phpmyadmin` (`yam_school_db`)

## Production Secret Override

Set the `JWT_SECRET` environment variable (or `Jwt__Key`) to override the development `Jwt:Key` in `appsettings.json`.

## Endpoints

| Method | Route | Auth | Description |
|---|---|---|---|
| `GET` | `/` | Public | Health check |
| `POST` | `/auth/login` | Public | Login with `staffId` + `password` |
| `POST` | `/auth/register` | Admin/Director | Create user account |
| `GET` | `/dashboard/stats` | Admin/Director/Accountant | General student/teacher counts and financial summaries |
| `GET` | `/dashboard/registrar` | Registrar | Academic-year filtered counts, trends, grade distribution, and paginated recent registrations |
| `GET` | `/dashboard/registrar/academic-years` | Registrar | Available academic-year options and the latest recorded year |
| `GET` | `/registrar/id-cards/students` | Registrar | Filtered and paginated card records, generation history, and configured school identity |
| `POST` | `/registrar/id-cards/preview` | Registrar | Selected card details and persistent random verification URLs; home/emergency fields are opt-in per request |
| `POST` | `/registrar/id-cards/print-records` | Registrar | Record generated downloads, prints, and reprints |
| `GET` | `/public/verify/student/{token}` | Public | Approved student ID, name, grade/section, enrollment status, and optionally configured photo |
| `GET` | `/students` | Authenticated | List students (includes `_id` for frontend compatibility; registrar responses omit finance fields) |
| `GET` | `/students/{id}` | Authenticated | Get student by SQL `Id` (finance fields omitted for registrars) |
| `GET` | `/students/student-id/{studentId}` | Authenticated | Get student by `studentId` (finance fields omitted for registrars) |
| `POST` | `/students` | Admin/Director/Registrar | Create student |
| `PATCH` | `/students/{id}` | Admin/Director/Registrar | Partial update student |
| `DELETE` | `/students/{id}` | Admin | Delete student |
| `GET` | `/teachers` | Authenticated | List teachers |
| `GET` | `/teachers/{id}` | Authenticated | Get teacher by SQL `Id` |
| `GET` | `/teachers/staff-id/{staffId}` | Authenticated | Get teacher by `staffId` |
| `POST` | `/teachers` | Admin | Create teacher |
| `PATCH` | `/teachers/{id}` | Admin | Partial update teacher |
| `DELETE` | `/teachers/{id}` | Admin | Delete teacher |
| `POST` | `/uploads/single` | Authenticated | Local file upload saved to `wwwroot/uploads` |

The registrar dashboard aggregates `Students` in the database; it does not fetch the full roster to calculate totals. Trend periods use `CreatedAt` (month, current calendar year, or a rolling 12-week window for "term") because the database does not currently have term/calendar entities. Class/section totals are distinct populated student grade-section pairs; there is no separate class catalog. Registrar student updates cannot change financial fields, and registrar student responses redact those values.

## Student ID cards

The registrar ID-card API reads the existing `Students` and `StudentGuardians` records. Startup creates the additive `StudentIdCardMetadata` table idempotently for the configured EF Core provider; it stores a 256-bit random public token and generation/reprint timestamps without changing existing student rows. Only the authenticated registrar card-preview endpoint returns residential/emergency details, and only when those fields are selected for the physical card. The anonymous verification endpoint never returns those fields, financial data, date of birth, or documents.

Configure the actual school details through `School__Name`, `School__Address`, `School__Phone`, `School__LogoUrl`, and `School__Tagline` environment variables (or the matching `School` settings in appsettings). Set `School__PublicBaseUrl` to the public frontend origin used by QR links; if it is omitted, the first `Cors:AllowedOrigins` value is used. Public student photos are disabled by default; set `School__ExposeStudentPhotoOnPublicVerification=true` only when the school permits it.

Browser printing lays out up to three student pairs per A4 portrait sheet. Each student's front and back are side-by-side on the same sheet; duplex printing is not required.
