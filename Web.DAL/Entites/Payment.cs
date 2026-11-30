using System;
using System.Collections.Generic;
using System.Text;

namespace Web.DAL.Entites
{
    public class Payment
    {
        public int PaymentId { get; set; }
        public string UserId { get; set; }
        public int CourseId { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }
        public string? TransactionId { get; set; }
        public string Status { get; set; }
        public DateTime PaymentDate { get; set; }
        public User User { get; set; }
        public Course Course { get; set; }
    }
}
