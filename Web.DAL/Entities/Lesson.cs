using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Enums;

namespace Web.DAL.Entities
{
    public class Lesson
    {
        public int LessonId { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public string? VideoUrl { get; set; }
        public int OrderNumber { get; set; }
        public int CourseId { get; set; }
        public Course Course { get; set; }
        public Quiz? Quiz { get; set; }
        public bool IsFreePreview { get; set; } = false;
        public ContentApprovalStatus ApprovalStatus { get; set; } = ContentApprovalStatus.PendingApproval;
        public string? RejectionReason { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public List<LessonProgress> LessonProgresses { get; set; } = new List<LessonProgress>();

    }
}
