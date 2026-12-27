using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineLearningPlatform.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace OnlineLearningPlatform.Data.Configurations
{
    public class StudentConfiguration : IEntityTypeConfiguration<Student>
    {
        public void Configure(EntityTypeBuilder<Student> builder)
        {
            builder.ToTable("Students");
            builder.HasKey(s => s.Id);

            builder.Property(s => s.FullName).IsRequired().HasMaxLength(150);
            builder.Property(s => s.Email).IsRequired().HasMaxLength(200);
            builder.Property(s => s.DateOfBirth).IsRequired();

            builder.HasIndex(s => s.Email).IsUnique();

            builder.HasData(
                new Student { Id = 1, FullName = "Ali Mahmoud", Email = "ali@student.dev", DateOfBirth = new DateTime(2001, 5, 12) },
                new Student { Id = 2, FullName = "Mona Samir", Email = "mona@student.dev", DateOfBirth = new DateTime(2002, 8, 22) }
            );
        }
    }
}
