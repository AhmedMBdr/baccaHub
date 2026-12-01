using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace Web.DAL.Entites
{
    public class User: IdentityUser
    {
        // Admin---Student
        
        public string FullName { get; set; }
        
        
        public DateTime CreatedAt { get; set; }
        public List<Review> Reviews { get; set; } = new List<Review>();
        public List<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public List<Payment> Payments { get; set; } = new List<Payment>();
    }
}
