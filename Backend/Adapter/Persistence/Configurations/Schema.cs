namespace Flow;

public static class Schema
{
    public static readonly string[] Codes = ["diagram.view_shared", "diagram.create", "diagram.edit_own", "diagram.delete_own", "diagram.share", "diagram.transfer", "diagram.restore", "diagram.edit_shared", "admin.user_manage", "admin.role_manage", "admin.metadata_view", "admin.log_view"];
    public static void Configure(ModelBuilder model)
    {
        model.UseCollation("utf8mb4_0900_ai_ci");
        var role = model.Entity<Role>();
        role.ToTable("roles");
        role.Property(item => item.Name).HasConversion<string>().HasMaxLength(16);
        role.HasIndex(item => item.Name).IsUnique();
        var grant = model.Entity<Grant>();
        grant.ToTable("role_permissions").HasKey(item => new { item.RoleId, item.Permission });
        grant.Property(item => item.Permission).HasConversion(item => Codes[(int)item], code => (Permission)Array.IndexOf(Codes, code)).HasMaxLength(64);
        role.HasMany(item => item.Grants).WithOne().HasForeignKey(item => item.RoleId).OnDelete(DeleteBehavior.Restrict);
        var user = model.Entity<Account>();
        user.ToTable("users");
        user.Property(item => item.Username).HasMaxLength(32);
        user.Property(item => item.PasswordHash).HasMaxLength(255);
        user.Property(item => item.IsEnabled).HasDefaultValue(true);
        user.HasIndex(item => item.Username).IsUnique();
        user.HasOne(item => item.Role).WithMany().HasForeignKey(item => item.RoleId).OnDelete(DeleteBehavior.Restrict);
        var folder = model.Entity<Folder>();
        folder.ToTable("folders");
        folder.Property(item => item.Name).HasMaxLength(64);
        folder.HasIndex(item => new { item.OwnerId, item.Name }).IsUnique();
        folder.HasOne<Account>().WithMany().HasForeignKey(item => item.OwnerId).OnDelete(DeleteBehavior.Restrict);
        var doc = model.Entity<Diagram>();
        doc.ToTable("diagrams");
        doc.Property(item => item.Title).HasMaxLength(128);
        doc.Property(item => item.CurrentVersion).IsConcurrencyToken().HasDefaultValue(1);
        doc.HasIndex(item => new { item.OwnerId, item.DeletedAt, item.UpdatedAt });
        doc.HasIndex(item => item.DeletedAt);
        doc.HasOne(item => item.Owner).WithMany().HasForeignKey(item => item.OwnerId).OnDelete(DeleteBehavior.Restrict);
        doc.HasOne(item => item.Creator).WithMany().HasForeignKey(item => item.CreatorId).OnDelete(DeleteBehavior.Restrict);
        doc.HasOne<Folder>().WithMany().HasForeignKey(item => item.FolderId).OnDelete(DeleteBehavior.SetNull);
        doc.OwnsOne(item => item.Link, link =>
        {
            link.Property(item => item.Token).HasColumnName("share_token").HasColumnType("varchar(43) CHARACTER SET ascii COLLATE ascii_bin");
            link.HasIndex(item => item.Token).IsUnique();
            link.Property(item => item.ExpiresAt).HasColumnName("share_expires_at");
            link.Property(item => item.RevokedAt).HasColumnName("share_revoked_at");
            link.Property(item => item.VisitCount).HasColumnName("share_visit_count").HasDefaultValue(0UL);
        });
        var version = model.Entity<Snapshot>();
        version.ToTable("diagram_versions", table => table.HasCheckConstraint("xml_limit", "OCTET_LENGTH(xml)<=5242880"));
        version.HasKey(item => new { item.DiagramId, item.VersionNumber });
        version.Property(item => item.Xml).HasColumnType("mediumtext");
        version.HasOne<Diagram>().WithMany().HasForeignKey(item => item.DiagramId).OnDelete(DeleteBehavior.Cascade);
        version.HasOne<Account>().WithMany().HasForeignKey(item => item.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        var member = model.Entity<Collaborator>();
        member.ToTable("collaborators").HasKey(item => new { item.DiagramId, item.UserId });
        member.Property(item => item.AccessLevel).HasConversion<string>().HasMaxLength(16);
        member.HasIndex(item => new { item.UserId, item.DiagramId });
        member.HasOne(item => item.User).WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);
        doc.HasMany(item => item.Collaborators).WithOne().HasForeignKey(item => item.DiagramId).OnDelete(DeleteBehavior.Cascade);
        var log = model.Entity<OperationLog>();
        log.ToTable("operation_logs");
        log.Property(item => item.Action).HasMaxLength(64);
        log.Property(item => item.TargetType).HasMaxLength(32);
        log.HasOne<Account>().WithMany().HasForeignKey(item => item.OperatorId).OnDelete(DeleteBehavior.Restrict);
        log.HasIndex(item => new { item.OperatorId, item.CreatedAt });
        log.HasIndex(item => new { item.TargetType, item.TargetId, item.CreatedAt });
        log.HasIndex(item => item.CreatedAt);
        foreach (var entity in model.Model.GetEntityTypes())
            foreach (var prop in entity.GetProperties())
            {
                if (!entity.IsOwned()) prop.SetColumnName(System.Text.Json.JsonNamingPolicy.SnakeCaseLower.ConvertName(prop.Name));
                if ((Nullable.GetUnderlyingType(prop.ClrType) ?? prop.ClrType) == typeof(DateTime)) prop.SetColumnType("datetime(3)");
            }
    }
}
