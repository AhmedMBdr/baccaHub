using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Entities;

namespace Web.DAL.Configurations
{
    public class CategoryConfig : IEntityTypeConfiguration<Category>
    {
        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Category> builder)
        {
            builder.HasKey(u => u.CategoryId);

            builder.Property(u => u.CategoryName).IsRequired().HasMaxLength(100);

            builder.Property(u => u.Description).IsRequired().HasMaxLength(2000);

        }
    }
}
