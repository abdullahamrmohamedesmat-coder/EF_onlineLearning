using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineLearningPlatform.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace OnlineLearningPlatform.Data.Configurations
{
    public class InstructorConfiguration : IEntityTypeConfiguration<Instructor>
    {
        public void Configure(EntityTypeBuilder<Instructor> builder)
        {
            builder.ToTable("Instructors");
            builder.HasKey(i => i.Id);

            builder.Property(i => i.FullName).IsRequired().HasMaxLength(150);
            builder.Property(i => i.Email).IsRequired().HasMaxLength(200);
            builder.Property(i => i.Bio).HasMaxLength(1000);
            builder.Property(i => i.JoinedDate).IsRequired();

            builder.HasIndex(i => i.Email).IsUnique();

            builder.HasData(
                new Instructor
                {
                    Id = 1,
                    FullName = "Omar Hassan",
                    Email = "omar@platform.dev",
                    Bio = "Senior .NET Instructor",
                    JoinedDate = new DateTime(2024, 1, 10)
                }
            );
        }
    }
}
