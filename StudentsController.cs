using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using StudentDataService.Data;
using StudentDataService.Models;

namespace StudentDataService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StudentsController : ControllerBase
{
    private const string AllStudentsCacheKey = "AllStudents";
    private readonly StudentRepository _repository;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _cacheDuration;

    public StudentsController(
        StudentRepository repository,
        IMemoryCache cache,
        IConfiguration configuration)
    {
        _repository = repository;
        _cache = cache;
        var minutes = configuration.GetValue<int>("CacheSettings:ExpirationMinutes", 5);
        _cacheDuration = TimeSpan.FromMinutes(Math.Max(1, minutes));
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        if (!_cache.TryGetValue(AllStudentsCacheKey, out List<Student>? students))
        {
            students = _repository.GetAll();
            _cache.Set(AllStudentsCacheKey, students, _cacheDuration);
        }

        return Ok(students);
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var student = _repository.GetById(id);
        return student is null ? NotFound(new { message = "Student not found." }) : Ok(student);
    }

    [HttpGet("disconnected")]
    public IActionResult GetDisconnected()
    {
        var dataSet = _repository.GetStudentsDataSet();
        var table = dataSet.Tables["Students"]!;
        var result = table.Rows.Cast<System.Data.DataRow>().Select(row => new Student
        {
            StudentId = Convert.ToInt32(row["StudentId"]),
            StudentName = Convert.ToString(row["StudentName"])!,
            Email = Convert.ToString(row["Email"])!,
            Course = Convert.ToString(row["Course"])!,
            Age = Convert.ToInt32(row["Age"])
        }).ToList();

        return Ok(result);
    }

    [HttpPost]
    public IActionResult Add([FromBody] Student student)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var id = _repository.AddStudentWithTransaction(student);
        _cache.Remove(AllStudentsCacheKey);

        return CreatedAtAction(nameof(GetById), new { id },
            new { message = "Student added successfully.", studentId = id });
    }

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] Student student)
    {
        if (id != student.StudentId)
            return BadRequest(new { message = "Route ID and StudentId must match." });

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        if (!_repository.Update(student))
            return NotFound(new { message = "Student not found." });

        _cache.Remove(AllStudentsCacheKey);
        return Ok(new { message = "Student updated successfully." });
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        if (!_repository.Delete(id))
            return NotFound(new { message = "Student not found." });

        _cache.Remove(AllStudentsCacheKey);
        return Ok(new { message = "Student deleted successfully." });
    }
}
