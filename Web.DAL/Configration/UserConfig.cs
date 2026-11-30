using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Entites;

namespace Web.DAL.Configration
{
  
        public class UserConfig : IEntityTypeConfiguration<User>
        {
            public void Configure(EntityTypeBuilder<User> builder)
            {
               

                builder.Property(n => n.FullName).IsRequired().HasMaxLength(100);

                builder.Property(n => n.Email).IsRequired().HasMaxLength(200);

                builder.HasIndex(n => n.Email).IsUnique();



                builder.Property(n => n.CreatedAt).IsRequired();




            }
        }
    }

