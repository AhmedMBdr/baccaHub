using System;
using System.Collections.Generic;
using System.Text;

namespace Web.DAL.Entites
{
    public class Category
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string Descripation { get; set; }
        public List<Course> Courses { get; set; } = new List<Course>();
    }
}
