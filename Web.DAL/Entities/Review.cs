using System;
using System.Collections.Generic;
using System.Text;

namespace Web.DAL.Entities
{
    public class Review
    {
        public int ReviewId { get; set; }//رقم التقييم
        public string UserId { get; set; }//رقم الطالب
        public int CourseId { get; set; }//رقم الكورس
        public int Rating { get; set; }//التقييم 1-5
        public string? Comment { get; set; }//تعليق الطالب
        public DateTime CreatedAt { get; set; }//تاريخ التقييم
        public User User { get; set; }
        public Course Course { get; set; }
    }
}
