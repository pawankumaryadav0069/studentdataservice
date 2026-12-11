# StudentDataService

ASP.NET Core 8 Web API demonstrating ADO.NET connected/disconnected access, transactions, parameterized SQL, and memory caching.

## Requirements
- Visual Studio 2022 with the .NET 8 SDK
- SQL Server and SQL Server Management Studio (SSMS)

## Setup
1. Open `Database/StudentDB.sql` in SSMS and execute it.
2. Open `StudentDataService.csproj` in Visual Studio.
3. In `appsettings.json`, update `DefaultConnection` to match your SQL Server instance.
   - Default instance: `Server=.;Database=StudentDB;Trusted_Connection=True;TrustServerCertificate=True;`
   - SQL Express example: `Server=.\SQLEXPRESS;Database=StudentDB;Trusted_Connection=True;TrustServerCertificate=True;`
4. Restore NuGet packages and run the project (F5).
5. Open the Swagger URL printed in the Visual Studio Output/terminal window, usually `/swagger`.

## API endpoints
- `GET /api/students` - all students (memory cached)
- `GET /api/students/{id}` - one student
- `GET /api/students/disconnected` - DataSet/SqlDataAdapter retrieval
- `POST /api/students` - creates student and audit log in one transaction
- `PUT /api/students/{id}` - updates student
- `DELETE /api/students/{id}` - deletes student

## POST example
```json
{
  "studentName": "Rahul Sharma",
  "email": "rahul@gmail.com",
  "course": "BCA",
  "age": 21
}
```

For PUT, include `studentId` matching the ID in the URL.

## Notes
- The repository uses `Microsoft.Data.SqlClient`.
- All SQL values are passed as parameters.
- POST uses a transaction to insert the student and corresponding audit log atomically.
- The all-students cache is invalidated after create, update, and delete.
