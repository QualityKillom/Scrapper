using Domain_Web.UsersEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure_Web.UsersConfiguration;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        // Указываем таблицу, в которой будет храниться сущность
        builder.ToTable("Users");

        // Первичный ключ
        builder.HasKey(u => u.Id);

        // Конфигурация свойства Id
        builder.Property(u => u.Id)
            .ValueGeneratedOnAdd(); // Guid генерируется автоматически при добавлении

        // Конфигурация свойства Username
        builder.Property(u => u.Username)
            .IsRequired()
            .HasMaxLength(50); // Максимальная длина имени пользователя

        // Уникальный индекс для Username
        builder.HasIndex(u => u.Username)
            .IsUnique();

        // Конфигурация свойства Password
        builder.Property(u => u.Password)
            .IsRequired()
            .HasMaxLength(100); // Учитываем, что пароли обычно хранятся в хешированном виде

        // Конфигурация свойства Email
        builder.Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(100);

        // Уникальный индекс для Email
        builder.HasIndex(u => u.Email)
            .IsUnique();

        // Конфигурация свойства AvatarUrl
        builder.Property(u => u.AvatarUrl)
            .IsRequired(false) // Поле необязательное
            .HasMaxLength(200); // Ограничение длины для URL
    }
}