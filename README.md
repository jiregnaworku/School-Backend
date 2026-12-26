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
| Teacher | `T100` | `teacher@yamschool.local` | `teachpass` |
| Staff | `S200` | `staff@yamschool.local` | `staffpass` |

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
| `POST` | `/auth/register` | Admin | Create user account |
| `GET` | `/dashboard/stats` | Authenticated | Student/teacher counts + attendance rate |
| `GET` | `/students` | Authenticated | List students (includes `_id` for frontend compatibility) |
| `GET` | `/students/{id}` | Authenticated | Get student by SQL `Id` |
| `GET` | `/students/student-id/{studentId}` | Authenticated | Get student by `studentId` |
| `POST` | `/students` | Admin | Create student |
| `PATCH` | `/students/{id}` | Admin | Partial update student |
| `DELETE` | `/students/{id}` | Admin | Delete student |
| `GET` | `/teachers` | Authenticated | List teachers |
| `GET` | `/teachers/{id}` | Authenticated | Get teacher by SQL `Id` |
| `GET` | `/teachers/staff-id/{staffId}` | Authenticated | Get teacher by `staffId` |
| `POST` | `/teachers` | Admin | Create teacher |
| `PATCH` | `/teachers/{id}` | Admin | Partial update teacher |
| `DELETE` | `/teachers/{id}` | Admin | Delete teacher |
| `POST` | `/uploads/single` | Authenticated | Local file upload saved to `wwwroot/uploads` |
