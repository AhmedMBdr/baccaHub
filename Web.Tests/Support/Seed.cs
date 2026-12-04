using Web.BLL;
using Web.DAL.Context;
using Web.DAL.Entites;
using Web.DAL.Enums;

namespace Web.Tests.Support;

public static class Seed
{
    public static Course Course(EcommerceDbContext db, bool published = true)
    {
        var category = new Category { CategoryName = "Test", Descripation = "Test" };
        var course = new Course
        {
            Title = "Test course",
            Category = category,
            CreatedAt = DateTime.UtcNow,
            IsPublished = published,
            ApprovalStatus = ContentApprovalStatus.Approved
        };
        db.Courses.Add(course);
        db.SaveChanges();
        return course;
    }

    public static Lesson Lesson(EcommerceDbContext db, Course course, int order = 1)
    {
        var lesson = new Lesson
        {
            CourseId = course.CourseId,
            Title = $"Lesson {order}",
            Content = "Text",
            OrderNumber = order,
            ApprovalStatus = ContentApprovalStatus.Approved
        };
        db.Lessons.Add(lesson);
        db.SaveChanges();
        return lesson;
    }

    public static User Student(EcommerceDbContext db)
    {
        var id = Guid.NewGuid().ToString("N");
        var user = new User
        {
            UserName = id,
            NormalizedUserName = id.ToUpperInvariant(),
            Email = $"{id}@example.test",
            NormalizedEmail = $"{id}@EXAMPLE.TEST",
            FullName = "Test Student",
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }

    public static Enrollment Enroll(EcommerceDbContext db, User user, Course course)
    {
        var enrollment = new Enrollment
        {
            UserId = user.Id,
            CourseId = course.CourseId,
            EnrollmentDate = DateTime.UtcNow,
            statues = EnrollmentStatuses.Active
        };
        db.Enrollments.Add(enrollment);
        db.SaveChanges();
        return enrollment;
    }

    public static Quiz Quiz(EcommerceDbContext db, Lesson lesson, int questions = 3)
    {
        var quiz = new Quiz
        {
            LessonId = lesson.LessonId,
            Questions = Enumerable.Range(1, questions).Select(index => new QuizQuestion
            {
                Text = $"Question {index}",
                OrderNumber = index,
                Answers = Enumerable.Range(1, 4).Select(answer => new QuizAnswer
                {
                    Text = $"Answer {answer}",
                    IsCorrect = answer == 1,
                    OrderNumber = answer
                }).ToList()
            }).ToList()
        };
        db.Quizzes.Add(quiz);
        db.SaveChanges();
        return quiz;
    }
}
