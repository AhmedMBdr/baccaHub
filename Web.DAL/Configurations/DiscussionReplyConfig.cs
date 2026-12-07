using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Web.DAL.Entities;

namespace Web.DAL.Configurations;

public class DiscussionReplyConfig : IEntityTypeConfiguration<DiscussionReply>
{
    public void Configure(EntityTypeBuilder<DiscussionReply> builder)
    {
        builder.HasKey(reply => reply.DiscussionReplyId);
        builder.Property(reply => reply.Body).IsRequired().HasMaxLength(3000);
        builder.Property(reply => reply.CreatedAt).IsRequired();

        builder.HasOne<DiscussionPost>()
            .WithMany()
            .HasForeignKey(reply => reply.DiscussionPostId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(reply => reply.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
