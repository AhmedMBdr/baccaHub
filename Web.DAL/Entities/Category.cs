using System;
using System.Collections.Generic;
using System.Text;

namespace Web.DAL.Entities
{
    public class Category
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string Description { get; set; }
        public List<Course> Courses { get; set; } = new List<Course>();
    }
}
