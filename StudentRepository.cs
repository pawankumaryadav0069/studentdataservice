using Microsoft.Data.SqlClient;
using StudentDataService.Models;
using System.Data;

namespace StudentDataService.Data;

public class StudentRepository
{
    private readonly string _connectionString;

    public StudentRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is missing.");
    }

    public List<Student> GetAll()
    {
        var students = new List<Student>();
        using var con = new SqlConnection(_connectionString);
        using var cmd = new SqlCommand(
            "SELECT StudentId, StudentName, Email, Course, Age FROM dbo.Students ORDER BY StudentId", con);

        con.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            students.Add(MapStudent(reader));

        return students;
    }

    public Student? GetById(int id)
    {
        using var con = new SqlConnection(_connectionString);
        using var cmd = new SqlCommand(
            "SELECT StudentId, StudentName, Email, Course, Age FROM dbo.Students WHERE StudentId = @Id", con);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        con.Open();
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? MapStudent(reader) : null;
    }

    public int Add(Student student)
    {
        using var con = new SqlConnection(_connectionString);
        using var cmd = new SqlCommand(@"
            INSERT INTO dbo.Students (StudentName, Email, Course, Age)
            VALUES (@Name, @Email, @Course, @Age);
            SELECT CAST(SCOPE_IDENTITY() AS int);", con);

        AddStudentParameters(cmd, student);
        con.Open();
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public bool Update(Student student)
    {
        using var con = new SqlConnection(_connectionString);
        using var cmd = new SqlCommand(@"
            UPDATE dbo.Students
            SET StudentName=@Name, Email=@Email, Course=@Course, Age=@Age
            WHERE StudentId=@Id;", con);

        AddStudentParameters(cmd, student);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = student.StudentId;
        con.Open();
        return cmd.ExecuteNonQuery() > 0;
    }

    public bool Delete(int id)
    {
        using var con = new SqlConnection(_connectionString);
        using var cmd = new SqlCommand(
            "DELETE FROM dbo.Students WHERE StudentId=@Id;", con);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        con.Open();
        return cmd.ExecuteNonQuery() > 0;
    }

    // Disconnected ADO.NET retrieval using SqlDataAdapter and DataSet.
    public DataSet GetStudentsDataSet()
    {
        var dataSet = new DataSet();
        using var con = new SqlConnection(_connectionString);
        using var adapter = new SqlDataAdapter(
            "SELECT StudentId, StudentName, Email, Course, Age FROM dbo.Students ORDER BY StudentId", con);
        adapter.Fill(dataSet, "Students");
        return dataSet;
    }

    // Atomic insert into Students and AuditLogs.
    public int AddStudentWithTransaction(Student student)
    {
        using var con = new SqlConnection(_connectionString);
        con.Open();
        using var transaction = con.BeginTransaction();

        try
        {
            int studentId;
            using (var cmd = new SqlCommand(@"
                INSERT INTO dbo.Students (StudentName, Email, Course, Age)
                VALUES (@Name, @Email, @Course, @Age);
                SELECT CAST(SCOPE_IDENTITY() AS int);", con, transaction))
            {
                AddStudentParameters(cmd, student);
                studentId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            using (var logCmd = new SqlCommand(@"
                INSERT INTO dbo.AuditLogs (StudentId, Action)
                VALUES (@StudentId, @Action);", con, transaction))
            {
                logCmd.Parameters.Add("@StudentId", SqlDbType.Int).Value = studentId;
                logCmd.Parameters.Add("@Action", SqlDbType.NVarChar, 50).Value = "Student Created";
                logCmd.ExecuteNonQuery();
            }

            transaction.Commit();
            return studentId;
        }
        catch
        {
            try { transaction.Rollback(); } catch { /* Preserve original exception. */ }
            throw;
        }
    }

    private static Student MapStudent(SqlDataReader reader) => new()
    {
        StudentId = reader.GetInt32(reader.GetOrdinal("StudentId")),
        StudentName = reader.GetString(reader.GetOrdinal("StudentName")),
        Email = reader.GetString(reader.GetOrdinal("Email")),
        Course = reader.GetString(reader.GetOrdinal("Course")),
        Age = reader.GetInt32(reader.GetOrdinal("Age"))
    };

    private static void AddStudentParameters(SqlCommand cmd, Student student)
    {
        cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = student.StudentName;
        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = student.Email;
        cmd.Parameters.Add("@Course", SqlDbType.NVarChar, 100).Value = student.Course;
        cmd.Parameters.Add("@Age", SqlDbType.Int).Value = student.Age;
    }
}
