using Microsoft.EntityFrameworkCore;
using OnlineLearningPlatform.Data;
using OnlineLearningPlatform.Entities;
using OnlineLearningPlatform.Enums;

namespace OnlineLearningPlatform;

internal class Program
{
    private static async Task Main(string[] args)
    {
        var options = new DbContextOptionsBuilder<LearningDbContext>()
            .UseSqlServer("Server=.;Database=OnlineLearningDb;Trusted_Connection=True;TrustServerCertificate=True;")
            .Options;

        using var context = new LearningDbContext(options);

        // Create
        var instructorId = await AddInstructor(context, "Nadia Adel", "nadia@platform.dev", "C# mentor");
        await AddCourse(context, "LINQ in Practice", "Hands-on queries", 95m, CourseLevel.Beginner, instructorId, 3);
        var studentIds = await AddStudents(context,
            new Student { FullName = "Youssef Tarek", Email = "youssef@student.dev", DateOfBirth = new DateTime(2000, 3, 10) },
            new Student { FullName = "Salma Khaled", Email = "salma@student.dev", DateOfBirth = new DateTime(2001, 11, 2) },
            new Student { FullName = "Karim Ashraf", Email = "karim@student.dev", DateOfBirth = new DateTime(1999, 7, 19) }
        );
        await EnrollStudent(context, studentIds[0], 1);
        await EnrollStudent(context, 2, 2);

        // Read
        await FindCourse(context, 1, "EF Core Mastery");
        await FilterCourses(context, 50m, 150m);
        await PrintSubCategories(context, 1);
        await PrintCourseRoster(context, 1);

        // Update
        await ChangePrice(context, 1, 140m);
        await UpdateProgress(context, 1, 1, 100, 95.5m);
        await UpdateProgress(context, 1, 1, 150, null);
        await PublishCourse(context, 2);

        // Delete
        await Unenroll(context, studentIds[0], 1);
        await TryDeleteCategoryWithException(context, 1);
        await SafeDeleteCategory(context, 4);
        await DeleteCourseWithEnrollments(context, 1);
    }

    private static async Task<int> AddInstructor(LearningDbContext db, string name, string email, string? bio)
    {
        var instructor = new Instructor
        {
            FullName = name,
            Email = email,
            Bio = bio,
            JoinedDate = DateTime.UtcNow
        };
        db.Instructors.Add(instructor);
        await db.SaveChangesAsync();
        Console.WriteLine($"Added instructor Id: {instructor.Id}");
        return instructor.Id;
    }

    private static async Task AddCourse(LearningDbContext db, string title, string? desc, decimal price, CourseLevel level, int instructorId, int categoryId)
    {
        if (!await db.Instructors.AnyAsync(i => i.Id == instructorId) || !await db.Categories.AnyAsync(c => c.Id == categoryId))
        {
            Console.WriteLine("Instructor or category not found. Course not added.");
            return;
        }

        var course = new Course
        {
            Title = title,
            Description = desc,
            Price = price,
            Level = level,
            IsPublished = false,
            PublishedDate = null,
            InstructorId = instructorId,
            CategoryId = categoryId
        };
        db.Courses.Add(course);
        await db.SaveChangesAsync();
        Console.WriteLine($"Added course Id: {course.Id}");
    }

    private static async Task<List<int>> AddStudents(LearningDbContext db, params Student[] students)
    {
        db.Students.AddRange(students);
        await db.SaveChangesAsync();
        var ids = students.Select(s => s.Id).ToList();
        Console.WriteLine($"Added students Ids: {string.Join(", ", ids)}");
        return ids;
    }

    private static async Task EnrollStudent(LearningDbContext db, int studentId, int courseId)
    {
        var studentExists = await db.Students.AnyAsync(s => s.Id == studentId);
        var course = await db.Courses.FirstOrDefaultAsync(c => c.Id == courseId);

        if (!studentExists)
        {
            Console.WriteLine("Enrollment refused: student not found.");
            return;
        }
        if (course is null)
        {
            Console.WriteLine("Enrollment refused: course not found.");
            return;
        }
        if (!course.IsPublished)
        {
            Console.WriteLine("Enrollment refused: course is not published.");
            return;
        }
        if (await db.Enrollments.AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId))
        {
            Console.WriteLine("Enrollment refused: student is already enrolled.");
            return;
        }

        db.Enrollments.Add(new Enrollment
        {
            StudentId = studentId,
            CourseId = courseId,
            EnrollmentDate = DateTime.UtcNow,
            ProgressPercentage = 0,
            Status = EnrollmentStatus.Active
        });
        await db.SaveChangesAsync();
        Console.WriteLine($"Student {studentId} enrolled in course {courseId}.");
    }

    private static async Task FindCourse(LearningDbContext db, int id, string title)
    {
        var byId = await db.Courses.FindAsync(id);
        Console.WriteLine(byId is null ? "By Id: not found" : $"By Id: {byId.Title}");

        var byTitle = await db.Courses.FirstOrDefaultAsync(c => c.Title == title);
        Console.WriteLine(byTitle is null ? "By Title: not found" : $"By Title: {byTitle.Id} - {byTitle.Title}");
    }

    private static async Task FilterCourses(LearningDbContext db, decimal minPrice, decimal maxPrice)
    {
        var list = await db.Courses
            .Where(c => c.Price >= minPrice && c.Price <= maxPrice)
            .OrderByDescending(c => c.Price)
            .Select(c => new { c.Title, c.Level, c.Price })
            .ToListAsync();

        foreach (var item in list)
            Console.WriteLine($"{item.Title} | {item.Level} | {item.Price}");
    }

    private static async Task PrintSubCategories(LearningDbContext db, int parentId)
    {
        var directSubs = await db.Categories
            .Where(c => c.ParentCategoryId == parentId)
            .Select(c => c.Name)
            .ToListAsync();
        Console.WriteLine($"Sub-categories of {parentId}: {string.Join(", ", directSubs)}");

        var topLevel = await db.Categories
            .Where(c => c.ParentCategoryId == null)
            .Select(c => c.Name)
            .ToListAsync();
        Console.WriteLine($"Top-level categories: {string.Join(", ", topLevel)}");
    }

    private static async Task PrintCourseRoster(LearningDbContext db, int courseId)
    {
        var studentIds = await db.Enrollments
            .Where(e => e.CourseId == courseId)
            .Select(e => e.StudentId)
            .ToListAsync();

        var names = await db.Students
            .Where(s => studentIds.Contains(s.Id))
            .Select(s => s.FullName)
            .ToListAsync();

        Console.WriteLine($"Course {courseId} enrolled count: {studentIds.Count}");
        foreach (var name in names)
            Console.WriteLine($"- {name}");
    }

    private static async Task ChangePrice(LearningDbContext db, int courseId, decimal newPrice)
    {
        var course = await db.Courses.FindAsync(courseId);
        if (course is null)
        {
            Console.WriteLine("Course not found.");
            return;
        }

        course.Price = newPrice;
        await db.SaveChangesAsync();
        Console.WriteLine($"Updated course {courseId} price to {newPrice}.");
    }

    private static async Task UpdateProgress(LearningDbContext db, int studentId, int courseId, int progress, decimal? grade)
    {
        if (progress is < 0 or > 100)
        {
            Console.WriteLine("Invalid progress: must be between 0 and 100.");
            return;
        }

        var enrollment = await db.Enrollments.FindAsync(studentId, courseId);
        if (enrollment is null)
        {
            Console.WriteLine("Enrollment not found.");
            return;
        }

        enrollment.ProgressPercentage = progress;
        if (progress == 100)
        {
            enrollment.Status = EnrollmentStatus.Completed;
            enrollment.FinalGrade = grade;
        }

        await db.SaveChangesAsync();
        Console.WriteLine($"Updated enrollment ({studentId}, {courseId}) progress to {progress}%.");
    }

    private static async Task PublishCourse(LearningDbContext db, int courseId)
    {
        var course = await db.Courses.FindAsync(courseId);
        if (course is null)
        {
            Console.WriteLine("Course not found.");
            return;
        }

        course.IsPublished = true;
        course.PublishedDate = DateTime.UtcNow;
        await db.SaveChangesAsync();
        Console.WriteLine($"Published course {courseId} on {course.PublishedDate:yyyy-MM-dd}.");
    }

    private static async Task Unenroll(LearningDbContext db, int studentId, int courseId)
    {
        var enrollment = await db.Enrollments.FindAsync(studentId, courseId);
        if (enrollment is null)
        {
            Console.WriteLine("Enrollment not found.");
            return;
        }

        db.Enrollments.Remove(enrollment);
        await db.SaveChangesAsync();
        Console.WriteLine($"Unenrolled student {studentId} from course {courseId}.");
    }

    private static async Task TryDeleteCategoryWithException(LearningDbContext db, int categoryId)
    {
        var category = await db.Categories.FindAsync(categoryId);
        if (category is null)
        {
            Console.WriteLine("Category not found.");
            return;
        }

        try
        {
            db.Categories.Remove(category);
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            Console.WriteLine($"Cannot delete category {categoryId}: {ex.Message}");
            db.Entry(category).State = EntityState.Unchanged;
        }
    }

    private static async Task SafeDeleteCategory(LearningDbContext db, int categoryId)
    {
        var category = await db.Categories.FindAsync(categoryId);
        if (category is null)
        {
            Console.WriteLine("Category not found.");
            return;
        }

        if (await db.Categories.AnyAsync(c => c.ParentCategoryId == categoryId))
        {
            Console.WriteLine("Category has sub-categories and cannot be deleted.");
            return;
        }

        db.Categories.Remove(category);
        await db.SaveChangesAsync();
        Console.WriteLine($"Deleted category {categoryId}.");
    }

    private static async Task DeleteCourseWithEnrollments(LearningDbContext db, int courseId)
    {
        var course = await db.Courses.FindAsync(courseId);
        if (course is null)
        {
            Console.WriteLine("Course not found.");
            return;
        }

        var beforeCount = await db.Enrollments.CountAsync(e => e.CourseId == courseId);
        db.Courses.Remove(course);
        await db.SaveChangesAsync();

        var afterCount = await db.Enrollments.CountAsync(e => e.CourseId == courseId);
        Console.WriteLine($"Course {courseId} deleted. Enrollments before: {beforeCount}, after: {afterCount}");
    }
}